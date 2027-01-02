using Microsoft.JSInterop;
using System;
using System.IO;
using System.Threading.Tasks;
using Visa2026.Module.Services;

namespace Visa2026.Blazor.Server.Services
{
    public class BlazorFileDownloader : IFileDownloader
    {
        private readonly IJSRuntime _jsRuntime;

        public BlazorFileDownloader(IJSRuntime jsRuntime)
        {
            _jsRuntime = jsRuntime;
        }

        public async Task DownloadAsync(string fileName, Stream stream, string contentType = "application/pdf")
        {
            using var memoryStream = new MemoryStream();
            await stream.CopyToAsync(memoryStream);
            var bytes = memoryStream.ToArray();
            var safeFileName = string.IsNullOrWhiteSpace(fileName) ? "download" : fileName;
            var safeContentType = string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType;

            try
            {
                await _jsRuntime.InvokeVoidAsync("visaZipDownload.saveBytes", safeFileName, safeContentType, bytes);
                return;
            }
            catch (JSException)
            {
                // The page may still be on the older download helper.
            }
            catch (InvalidOperationException)
            {
                // The circuit is gone; there is no browser to save into.
                return;
            }

            var escapedName = safeFileName.Replace("\\", "\\\\").Replace("'", "\\'");
            var base64 = Convert.ToBase64String(bytes);
            await _jsRuntime.InvokeVoidAsync("eval", $@"
                var link = document.createElement('a');
                link.download = '{escapedName}';
                link.href = 'data:{safeContentType};base64,{base64}';
                document.body.appendChild(link);
                link.click();
                document.body.removeChild(link);
            ");
        }
    }
}
