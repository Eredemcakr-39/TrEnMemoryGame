#import <UIKit/UIKit.h>

extern "C" void TrEnTriggerHaptic(int kind)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        switch (kind)
        {
            case 1: // Selection
            {
                UISelectionFeedbackGenerator *gen = [[UISelectionFeedbackGenerator alloc] init];
                [gen prepare];
                [gen selectionChanged];
                break;
            }
            case 2: // MediumImpact
            {
                UIImpactFeedbackGenerator *gen = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleMedium];
                [gen prepare];
                [gen impactOccurred];
                break;
            }
            case 3: // Success
            {
                UINotificationFeedbackGenerator *gen = [[UINotificationFeedbackGenerator alloc] init];
                [gen prepare];
                [gen notificationOccurred:UINotificationFeedbackTypeSuccess];
                break;
            }
            case 4: // Warning
            {
                UINotificationFeedbackGenerator *gen = [[UINotificationFeedbackGenerator alloc] init];
                [gen prepare];
                [gen notificationOccurred:UINotificationFeedbackTypeWarning];
                break;
            }
            case 5: // HeavyImpact
            {
                UIImpactFeedbackGenerator *gen = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleHeavy];
                [gen prepare];
                [gen impactOccurred];
                break;
            }
            default: // LightTap (0)
            {
                UIImpactFeedbackGenerator *gen = [[UIImpactFeedbackGenerator alloc] initWithStyle:UIImpactFeedbackStyleLight];
                [gen prepare];
                [gen impactOccurred];
                break;
            }
        }
    });
}
