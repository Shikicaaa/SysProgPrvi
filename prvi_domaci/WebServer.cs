using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Net;
using System.Threading;
using System.IO;
using System.Text;

namespace prvi_domaci
{
    public class WebServer
    {
        public readonly HttpListener listener = new HttpListener();
        private readonly string rootDir;

        private readonly ConcurrentDictionary<string, byte[]> cache = new ConcurrentDictionary<string, byte[]>();

        public WebServer(string url, string root)
        {
            if (!HttpListener.IsSupported)
            {
                throw new NotSupportedException("Listener not supported");
            }
            listener.Prefixes.Add(url);
            rootDir = root;
        }

        public void Start()
        {
            listener.Start();
            ThreadPool.SetMaxThreads(10, 10);
            ThreadSafeLogger.Log("Server started");

            while (true)
            {
                try
                {
                    var context = listener.GetContext();

                    ThreadPool.QueueUserWorkItem(ProcessRequest, context);
                }
                catch (Exception ex)
                {
                    ThreadSafeLogger.Log($"Error in main loop. Traceback: {ex.Message}");
                }
            }
        }
        private void ProcessRequest(object state)
        {
            var context = (HttpListenerContext)state;
            var request = context.Request;
            var response = context.Response;
            var requestUrl = request.Url.AbsolutePath;

            ThreadSafeLogger.Log($"Received request: {request.HttpMethod} {requestUrl}");
            try
            {
                byte[] buffer;
                if (cache.TryGetValue(requestUrl, out buffer))
                {
                    ThreadSafeLogger.Log($"Cache hit for request: {requestUrl}");
                    response.ContentType = GetContentType(requestUrl);
                    response.ContentLength64 = buffer.Length;
                    response.OutputStream.Write(buffer, 0, buffer.Length);
                }
                else
                {
                    if (requestUrl == "/" || requestUrl == "/index.html")
                    {
                        HandleRootRequest(response);
                    }
                    else
                    {
                        HandleFileRequest(requestUrl, response);
                    }
                }
            }
            catch (Exception ex)
            {
                ThreadSafeLogger.Log($"Error occured for {requestUrl}: {ex.Message}");
                response.StatusCode = 500;
            }
            finally
            {
                response.OutputStream.Close();
            }
        }
        private void HandleRootRequest(HttpListenerResponse response)
        {
            ThreadSafeLogger.Log("Generating files from root dir.");
            var files = Directory.GetFiles(rootDir);
            var sb = new StringBuilder("<html><head><title> File list</title></head><body><h1>List of available files:</h1><ul>");
            foreach (var file in files)
            {
                var fileName = Path.GetFileName(file);
                var encodedName = WebUtility.UrlEncode(fileName);
                sb.Append($"<li><a href='/{encodedName}'>{fileName}</a></li>");
            }
            sb.Append("</ul></body></html>");

            var buffer = Encoding.UTF8.GetBytes(sb.ToString());
            response.ContentType = "text/html";
            response.ContentLength64 = buffer.Length;
            response.OutputStream.Write(buffer, 0, buffer.Length);

            cache.TryAdd("/", buffer);
            ThreadSafeLogger.Log("File list sent and cached.");
        }
        private void HandleFileRequest(string url, HttpListenerResponse response)
        {
            var fileName = WebUtility.UrlDecode(url.Substring(1));
            var filePath = Path.Combine(rootDir, fileName);

            if (File.Exists(filePath))
            {
                ThreadSafeLogger.Log($"Sending {filePath} from memory.");
                var buffer = File.ReadAllBytes(filePath);

                response.ContentType = GetContentType(url);
                response.ContentLength64 = buffer.Length;
                response.OutputStream.Write(buffer, 0, buffer.Length);
                cache.TryAdd(url, buffer);
                ThreadSafeLogger.Log($"File {filePath} sent and cached");
            }
            else
            {
                ThreadSafeLogger.Log($"File '{filePath}' not found (404).");
                response.StatusCode = (int)HttpStatusCode.NotFound;
                var buffer = Encoding.UTF8.GetBytes("<html><body><h1>404 - File not ofund</h1></body></html>");
                response.ContentType = "text/html";
                response.ContentLength64 = buffer.Length;
                response.OutputStream.Write(buffer, 0, buffer.Length);
            }
        }
        private string GetContentType(string url)
        {
            var extension = Path.GetExtension(url).ToLowerInvariant();
            switch (extension)
            {
                case ".pdf": return "application/pdf";
                case ".jpg": return "image/jpeg";
                case ".jpeg": return "image/jpeg";
                case ".png": return "image/png";
                case ".txt": return "text/plain";
                case ".html": return "text/html";
                default: return "application/octet-stream";
            }
        }
    }
}
