using AgredoApplication.MVVM.Services.Abstractions.Navigation;
using AgredoApplication.MVVM.Services.Abstractions.UI;
using UniFit.Data.Sharing;
using UniFit.Services.Localization;
using UniFit.Services.Sharing;
using UniFit.ViewModels.Navigation;

namespace UniFit.ViewModels.Sharing;

/// <summary>The questions around sharing, the same for plans and equipment.</summary>
public sealed class ShareFlow(ISharingService sharing, IDialogService dialogs, INavigationService navigation, ILocalizationService localization)
{
    public async Task ShareAsync(SharedContent? content)
    {
        if (content is null)
        {
            await TellAsync("Share_Title", localization["Share_Nothing"]);
            return;
        }

        var (send, save, nearby) = (localization["Share_File"], localization["Share_Save"], localization["Share_Nearby"]);
        var choice = await dialogs.ShowActionSheetAsync(sharing.Describe(content), localization["Common_Cancel"], [nearby, send, save]);
        try
        {
            if (choice == nearby)
            {
                sharing.Outgoing = content;
                await navigation.GoToAsync(Routes.Sync);
            }
            else if (choice == send)
            {
                await sharing.ShareFileAsync(content);
            }
            else if (choice == save && await sharing.SaveFileAsync(content))
            {
                await TellAsync("Backup_SavedTitle", localization["Share_Saved"]);
            }
        }
        catch (Exception exception)
        {
            await TellAsync("Backup_FailedTitle", exception.Message);
        }
    }

    /// <summary>Lets the user choose a file and adds what is in it.</summary>
    public async Task ImportAsync()
    {
        try
        {
            if (await sharing.OpenFileAsync() is not { } content || !await ConfirmAsync("Share_ImportTitle", sharing.Describe(content)))
            {
                return;
            }

            await TellAsync(await sharing.ImportAsync(content));
        }
        catch (ShareException exception)
        {
            await TellAsync("Backup_FailedTitle", localization[exception.Problem switch
            {
                ShareProblem.TooNew => "Share_TooNew",
                ShareProblem.IsBackup => "Share_IsBackup",
                _ => "Share_Unreadable",
            }]);
        }
        catch (Exception exception)
        {
            await TellAsync("Backup_FailedTitle", exception.Message);
        }
    }

    /// <summary>Another device sends something.</summary>
    public Task<bool> ConfirmAsync(string deviceName, SharedContent content) =>
        ConfirmAsync("Share_ReceiveTitle", localization.Format("Share_ReceiveText", deviceName, sharing.Describe(content)));

    public Task TellAsync(ImportResult result) => TellAsync(
        "Share_AddedTitle",
        result.IsEmpty ? localization["Share_AddedNothing"] : localization.Format("Share_AddedText", result.Plans, result.Equipment));

    private Task<bool> ConfirmAsync(string title, string text) =>
        dialogs.ConfirmAsync(localization[title], text, localization["Share_Add"], localization["Common_Cancel"]);

    private Task TellAsync(string title, string text) => dialogs.AlertAsync(localization[title], text, localization["Common_Close"]);
}
