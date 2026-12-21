#import <UIKit/UIKit.h>
#import <dispatch/dispatch.h>

// Matches HapticIntensity. Each generator is created on first use and owned by the main queue.
static void PlayOnMainQueue(int intensity)
{
    if ([UIApplication sharedApplication].applicationState != UIApplicationStateActive) return;
    if (intensity == 3)
    {
        static UINotificationFeedbackGenerator *success;
        if (!success) success = [[UINotificationFeedbackGenerator alloc] init];
        [success notificationOccurred:UINotificationFeedbackTypeSuccess];
        return;
    }

    if (intensity < 0 || intensity > 2) return;
    static UIImpactFeedbackGenerator *impacts[3];
    if (!impacts[intensity])
    {
        const UIImpactFeedbackStyle styles[] = {
            UIImpactFeedbackStyleLight, UIImpactFeedbackStyleMedium, UIImpactFeedbackStyleHeavy
        };
        impacts[intensity] = [[UIImpactFeedbackGenerator alloc] initWithStyle:styles[intensity]];
    }
    [impacts[intensity] impactOccurred];
}

extern "C" void BeatitudePlayHaptic(int intensity)
{
    if ([NSThread isMainThread]) PlayOnMainQueue(intensity);
    else dispatch_async(dispatch_get_main_queue(), ^{ PlayOnMainQueue(intensity); });
}
