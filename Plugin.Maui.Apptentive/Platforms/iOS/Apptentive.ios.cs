using ApptentiveKit.iOS;
using Foundation;
using System.IO;

namespace Plugin.Maui.Apptentive;

public partial interface IApptentive {
    void Register(Configuration Configuration, Action<bool> completion);
}

partial class ApptentiveImplementation: IApptentive
{
    // ApptentiveKit 7.4+ is @MainActor: calling it off the main thread crashes
    // (EXC_BREAKPOINT in swift_task_checkIsolated). Marshal every call to the main thread.
    private static readonly NSObject MainThreadInvoker = new NSObject();

    private static void OnMain(Action action)
    {
        if (NSThread.IsMain) {
            action();
        } else {
            MainThreadInvoker.InvokeOnMainThread(action);
        }
    }

    private static T OnMain<T>(Func<T> func)
    {
        if (NSThread.IsMain) {
            return func();
        }

        T result = default!;
        MainThreadInvoker.InvokeOnMainThread(() => result = func());
        return result;
    }
    public event EventNotificationHandler? EventEngaged;

    public event AuthenticationFailureHandler? AuthenticationFailed;

    public void Register(Configuration Configuration, Action<bool>? completion)
    {
        NSNotificationCenter.DefaultCenter.AddObserver(new NSString("com.apptentive.apptentiveEventEngaged"), HandleEventEngaged, null);
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.AuthenticationFailureCallback = HandleAuthenticationFailed);

        ApptentiveConfiguration iosConfiguration = new ApptentiveConfiguration(Configuration.ApptentiveKey, Configuration.ApptentiveSignature);
        iosConfiguration.LogLevel = (ApptentiveKit.iOS.ApptentiveLogLevel)Configuration.LogLevel;
        iosConfiguration.ShouldSanitizeLogMessages = Configuration.ShouldSanitizeLogMessages;
        iosConfiguration.DistributionName = Configuration.DistributionName;
        iosConfiguration.DistributionVersion = Configuration.DistributionVersion;
        iosConfiguration.Region = Configuration.Region;
        iosConfiguration.OverrideBaseUrl = NSUrl.FromString(Configuration.OverrideBaseUrl);

        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.Theme = UITheme.CustomerOnly);

		OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.Register(iosConfiguration, completion));
    }

    public void Engage(string Event, Action<bool>? completion = null) {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.Engage(Event, null, completion));
    }

    public void CanShowInteraction(string Event, Action<bool> completion) {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.QueryCanShowInteraction(Event, (bool result) => completion(result)));
    }

    public void PresentMessageCenter() {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.PresentMessageCenter(null));
    }

    public void CanShowMessageCenter(Action<bool> completion) {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.QueryCanShowMessageCenter((bool result) => completion(result)));
    }

    public void SetPersonName(string PersonName) {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.PersonName = PersonName);
    }

    public void setPersonEmailAddress(string PersonEmailAddress) {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.PersonEmailAddress = PersonEmailAddress);
    }

    public void addCustomPersonData(string Key, string Value) {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.AddCustomPersonData(Value, Key));
    }

    public void addCustomPersonData(string Key, double Value) {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.AddCustomPersonData(new NSNumber(Value), Key));
    }

    // TODO: Add overloads for int, float, etc.?

    public void addCustomPersonData(string Key, bool Value) {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.AddCustomPersonData(Value, Key));
    }

    public void removeCustomPersonData(string Key) {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.RemoveCustomPersonData(Key));
    }

    public void addCustomDeviceData(string Key, string Value) {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.AddCustomDeviceData(Value, Key));
    }

    public void addCustomDeviceData(string Key, double Value) {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.AddCustomDeviceData(new NSNumber(Value), Key));
    }

    // TODO: Add overloads for int, float, etc.?

    public void addCustomDeviceData(string Key, bool Value) {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.AddCustomDeviceData(Value, Key));

    }

    public void removeCustomDeviceData(string Key) {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.RemoveCustomDeviceData(Key));
    }

    // TODO: Push notification integration
    // This should maybe be platform-specific, where they `using` the native module. 

    public int UnreadMessageCount { get {
        return OnMain(() => (int)ApptentiveKit.iOS.Apptentive.Shared.UnreadMessageCount);
    }}

    public void sentAttachmentText(string Text) {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.SendAttachment(Text));
    }

    //public void sendAttachmentImage(System.Drawing.Image image) {
        // FIXME: Not clear how to turn System.Drawing.Image into UIImage. 
        //ApptentiveKit.iOS.Apptentive.Shared.sendAttachment()
    //}

    public void sendAttachmentFile(System.IO.Stream File, string MimeType) {
        var Data = NSData.FromStream(File);

        if (Data != null) {
            OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.SendAttachment(Data, MimeType));
        } else {
            // FIXME: log an error?
        }
    }

    public void LogIn(string Token, Action<bool, string?>? Completion) {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.LogIn(Token, (bool Success, NSError Error) => Completion?.Invoke(Success, Error?.LocalizedDescription) ));
    }

    public void LogOut() {
        // A dismissed Message Center can stay alive while a .NET wrapper still references it,
        // and ApptentiveKit 7.4 crashes when that Message Center redraws after log out
        // (Index out of range in MessageCenterViewModel). Release such wrappers first.
        GC.Collect();
        GC.WaitForPendingFinalizers();
        MainThreadInvoker.BeginInvokeOnMainThread(() => ApptentiveKit.iOS.Apptentive.Shared.LogOut());
    }

    public void UpdateToken(string Token, Action<bool>? Completion) {
        OnMain(() => ApptentiveKit.iOS.Apptentive.Shared.UpdateToken(Token, Completion));
    }

    private void HandleEventEngaged(NSNotification notification)
    {
        if (EventEngaged != null) {
            string? name = notification.UserInfo?.ValueForKey(new NSString("eventType"))?.ToString();
            string? type = notification.UserInfo?.ValueForKey(new NSString("interactionType"))?.ToString();
            string? id = notification.UserInfo?.ValueForKey(new NSString("interactionID"))?.ToString();
            string? source = notification.UserInfo?.ValueForKey(new NSString("eventSource"))?.ToString();

            EventEngaged?.Invoke(name, type, id, source);
        }   
    }

    private void HandleAuthenticationFailed(ApptentiveAuthenticationFailureReason reason, string? error)
    {        
        AuthenticationFailed?.Invoke((AuthenticationFailureReason)reason, error);
    }
}