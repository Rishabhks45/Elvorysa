using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;
using Elvorysa.Contracts;
using Elvorysa.Mobile.Authentication;

namespace Elvorysa.Mobile.Services;

public static class InvoiceSharing
{
    // Store a uniquely named private cache copy; never trust a remote filename as a path.
    // Do not delete it immediately after opening the OS share sheet: the recipient may
    // still need to read it. Expired cache copies are removed on subsequent shares.
    public static async Task ShareAsync(GstInvoicePdf pdf, CustomerSession session, SessionIdentity owner, CancellationToken ct)
    {
        if (pdf.Content is not { Length: >= 5 and <= 20 * 1024 * 1024 } bytes ||
            !bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8))
            throw new InvalidDataException("Invalid PDF document.");
        var root = Path.Combine(FileSystem.CacheDirectory, "sharing-root", "elvorysa-invoices");
        Directory.CreateDirectory(root);
        foreach (var folder in Directory.EnumerateDirectories(root))
        {
            try { if (Directory.GetCreationTimeUtc(folder) < DateTime.UtcNow.AddDays(-1)) Directory.Delete(folder, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        var directory = Path.Combine(root, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var name = new string((Path.GetFileNameWithoutExtension(pdf.FileName ?? "invoice") ?? "invoice")
            .Where(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_').Take(80).ToArray());
        var path = Path.Combine(directory, (string.IsNullOrWhiteSpace(name) ? "invoice" : name) + ".pdf");
        try
        {
            await File.WriteAllBytesAsync(path, bytes, ct);
            ct.ThrowIfCancellationRequested();
            if (!ReferenceEquals(owner, session.Identity)) throw new UnauthorizedAccessException("Session changed.");
            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                ct.ThrowIfCancellationRequested();
                if (!ReferenceEquals(owner, session.Identity)) throw new UnauthorizedAccessException("Session changed.");
                await Share.Default.RequestAsync(new ShareFileRequest { Title = "Save or share GST document", File = new ShareFile(path, "application/pdf") });
            });
        }
        catch
        {
            try { Directory.Delete(directory, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            throw;
        }
    }
}
