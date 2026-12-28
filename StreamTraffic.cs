namespace HikDoorGuard;

// Counts bytes delivered by the SDK preview callbacks for this process.
internal static class StreamTraffic
{
    private static long _received;
    private static readonly HCNetSDK.RealDataCallback Callback = (_, _, _, size, _) =>
        System.Threading.Interlocked.Add(ref _received, size);

    public static long Received => System.Threading.Interlocked.Read(ref _received);
    public static void Count(uint size) => System.Threading.Interlocked.Add(ref _received, size);

    public static int Start(int user, ref HCNetSDK.NET_DVR_PREVIEWINFO preview) =>
        HCNetSDK.RealPlayWithCallback(user, ref preview, Callback, IntPtr.Zero);
}
