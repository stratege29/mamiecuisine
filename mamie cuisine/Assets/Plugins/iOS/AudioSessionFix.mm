/// AudioSessionFix.mm
/// Configures AVAudioSession for playback category so that:
/// - Audio plays even when the iPhone ringer/silent switch is OFF
/// - Audio mixes with background music apps (AVAudioSessionCategoryOptionMixWithOthers)
/// Uses +load so it runs before any Unity or app startup code.

#import <AVFoundation/AVFoundation.h>

@interface AudioSessionFix : NSObject
@end

@implementation AudioSessionFix

+ (void)load {
    AVAudioSession *session = [AVAudioSession sharedInstance];
    [session setCategory:AVAudioSessionCategoryPlayback
             withOptions:AVAudioSessionCategoryOptionMixWithOthers
                   error:nil];
    [session setPreferredSampleRate:48000 error:nil];
    NSLog(@"[AudioSessionFix] AVAudioSession configured: Playback + MixWithOthers (48kHz preferred)");
}

@end
