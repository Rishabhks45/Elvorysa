using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Media;
using Microsoft.Maui.Storage;
namespace Elvorysa.Mobile.Services;

public static class NativePhoto
{
    public static async Task<byte[]?> ChooseAsync(bool camera, CancellationToken ct)
    {
        var file = await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var options = new MediaPickerOptions { Title = "Profile photo", SelectionLimit = 1, MaximumWidth = 1600, MaximumHeight = 1600, CompressionQuality = 85, RotateImage = true, PreserveMetaData = false };
            if (camera)
            {
                if (!MediaPicker.Default.IsCaptureSupported) throw new InvalidOperationException("Camera is unavailable.");
                return await MediaPicker.Default.CapturePhotoAsync(options);
            }
            var photos = await MediaPicker.Default.PickPhotosAsync(options);
            return photos.FirstOrDefault();
        });
        if (file is null) return null;
        ct.ThrowIfCancellationRequested();
        await using var stream = await file.OpenReadAsync();
        using var output = new MemoryStream();
        var buffer = new byte[8192]; int count;
        while ((count = await stream.ReadAsync(buffer, ct)) > 0)
        {
            if (output.Length + count > 8 * 1024 * 1024) throw new InvalidDataException("Choose an image under 8 MB.");
            output.Write(buffer, 0, count);
        }
        return output.ToArray();
    }
}
