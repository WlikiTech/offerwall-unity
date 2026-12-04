// Rewardrail Offerwall: the C entry points the Unity C# code calls with [DllImport("__Internal")].
//
// The Swift SDK (pod RewardrailOfferwall) has no Objective-C interface, so this file forwards to
// RewardrailUnityBridge.swift, which exports plain C functions with @_cdecl. This file owns the two Unity symbols
// Swift cannot see without a bridging header: UnityGetGLViewController() (the presenter) and UnitySendMessage()
// (events back to C#, delivered on Unity's main thread).

#import <UIKit/UIKit.h>

extern "C" {
    // Unity's iOS trampoline (Classes/UnityAppController.h, Classes/UnityInterface.h).
    UIViewController* UnityGetGLViewController(void);
    void UnitySendMessage(const char* obj, const char* method, const char* msg);

    // RewardrailUnityBridge.swift (@_cdecl).
    typedef void (*RewardrailBridgeEmitter)(const char* method, const char* message);
    void RewardrailBridge_SetEmitter(RewardrailBridgeEmitter emitter);
    int RewardrailBridge_Init(const char* placementKey, const char* endpoint, int fullscreen, int hasLoaderColor, float red, float green, float blue, float alpha);
    int RewardrailBridge_SetUser(const char* userId, int64_t timestamp, const char* signature);
    void RewardrailBridge_SetAdvertisingId(const char* idfa);
    void RewardrailBridge_ShowOfferwall(void* presenter);
}

// Must match RewardrailDispatcher.GameObjectName in Runtime/Internal/RewardrailDispatcher.cs.
static const char* const kRewardrailCallbackObject = "RewardrailCallbacks";

static void RewardrailUnityEmit(const char* method, const char* message)
{
    UnitySendMessage(kRewardrailCallbackObject, method, message != NULL ? message : "");
}

static void RewardrailEnsureEmitter(void)
{
    static dispatch_once_t once;
    dispatch_once(&once, ^{
        RewardrailBridge_SetEmitter(&RewardrailUnityEmit);
    });
}

extern "C" int RewardrailUnity_Init(const char* placementKey, const char* endpoint, int fullscreen, int hasLoaderColor, float red, float green, float blue, float alpha)
{
    RewardrailEnsureEmitter();
    return RewardrailBridge_Init(placementKey, endpoint, fullscreen, hasLoaderColor, red, green, blue, alpha);
}

extern "C" int RewardrailUnity_SetUser(const char* userId, int64_t timestamp, const char* signature)
{
    RewardrailEnsureEmitter();
    return RewardrailBridge_SetUser(userId, timestamp, signature);
}

extern "C" void RewardrailUnity_SetAdvertisingId(const char* idfa)
{
    RewardrailBridge_SetAdvertisingId(idfa);
}

extern "C" void RewardrailUnity_ShowOfferwall(void)
{
    RewardrailEnsureEmitter();
    UIViewController* root = UnityGetGLViewController();
    RewardrailBridge_ShowOfferwall((__bridge void*)root);
}
