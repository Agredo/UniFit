#if WINDOWS
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
#elif ANDROID
using Android.Views;
using NativeView = Android.Views.View;
#elif IOS
using UIKit;
#endif

namespace UniFit.Maui.Figure3D;

/// <summary>
/// Decides who gets a finger that comes down on the figure. A page that scrolls would take every touch away after a
/// few millimetres. Now the first movement counts: sideways the finger belongs to the figure until it is lifted, up
/// or down it scrolls the page. Where nothing scrolls, the figure gets everything.
/// </summary>
internal static class TurnGesture
{
#if WINDOWS
    private const double Slop = 10;

    public static void Attach(UIElement view)
    {
        Windows.Foundation.Point? start = null;

        // Otherwise the page takes the finger before the view sees where it goes.
        view.ManipulationMode = ManipulationModes.None;
        On(UIElement.PointerPressedEvent, e => start = e.Pointer.PointerDeviceType == PointerDeviceType.Touch ? e.GetCurrentPoint(view).Position : null);
        On(UIElement.PointerMovedEvent, e =>
        {
            if (start is not { } from)
            {
                return;
            }

            var now = e.GetCurrentPoint(view).Position;
            var (sideways, upright) = (Math.Abs(now.X - from.X), Math.Abs(now.Y - from.Y));
            if (Math.Max(sideways, upright) < Slop)
            {
                return;
            }

            start = null;
            if (upright > sideways)
            {
                view.ManipulationMode = ManipulationModes.System;
                if (!UIElement.TryStartDirectManipulation(e.Pointer))
                {
                    view.ManipulationMode = ManipulationModes.None;
                }
            }
        });
        On(UIElement.PointerReleasedEvent, _ => Reset());
        On(UIElement.PointerCanceledEvent, _ => Reset());
        On(UIElement.PointerCaptureLostEvent, _ => Reset());

        // The figure has no use for the wheel or two fingers on a touchpad, but Stride keeps them from the page.
        On(UIElement.PointerWheelChangedEvent, e => e.Handled = false);

        // Stride marks its events as handled, they are needed all the same.
        void On(RoutedEvent routed, Action<PointerRoutedEventArgs> action) =>
            view.AddHandler(routed, new PointerEventHandler((_, e) => action(e)), handledEventsToo: true);

        void Reset()
        {
            start = null;
            view.DispatcherQueue.TryEnqueue(() => view.ManipulationMode = ManipulationModes.None);
        }
    }
#elif ANDROID
    public static void Attach(NativeView view)
    {
        var slop = ViewConfiguration.Get(view.Context)?.ScaledTouchSlop ?? 0;
        var (x, y) = (0f, 0f);
        var isOpen = false;
        view.Touch += (_, e) =>
        {
            e.Handled = false; // Stride reads it as well.
            switch (e.Event?.ActionMasked)
            {
                case MotionEventActions.Down:
                    (x, y) = (e.Event.GetX(), e.Event.GetY());
                    isOpen = IsOnScrollingPage(view);
                    view.Parent?.RequestDisallowInterceptTouchEvent(true);
                    break;

                case MotionEventActions.Move when isOpen:
                    var (sideways, upright) = (Math.Abs(e.Event.GetX() - x), Math.Abs(e.Event.GetY() - y));
                    if (Math.Max(sideways, upright) >= slop)
                    {
                        isOpen = false;
                        view.Parent?.RequestDisallowInterceptTouchEvent(sideways >= upright);
                    }

                    break;
            }
        };
    }

    private static bool IsOnScrollingPage(NativeView view)
    {
        for (var parent = view.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent is NativeView around && (around.CanScrollVertically(1) || around.CanScrollVertically(-1)))
            {
                return true;
            }
        }

        return false;
    }
#elif IOS
    public static void Attach(UIView view) => view.AddGestureRecognizer(new UIPanGestureRecognizer
    {
        CancelsTouchesInView = false, // Stride reads the touches themselves.
        ShouldBegin = recognizer =>
        {
            var speed = ((UIPanGestureRecognizer)recognizer).VelocityInView(recognizer.View);
            return Math.Abs(speed.X) >= Math.Abs(speed.Y);
        },

        // The page waits until it is clear where the finger goes.
        ShouldBeRequiredToFailBy = (_, other) => other is UIPanGestureRecognizer && other.View is UIScrollView,
    });
#endif
}
