using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace UnityEngine.Networking
{
    public class UploadHandler { public byte[] data; }
    public class UploadHandlerRaw : UploadHandler
    {
        public UploadHandlerRaw(byte[] b) { data = b ?? new byte[0]; }
    }

    public class DownloadHandler
    {
        internal string _text = "";
        public string text { get { return _text ?? ""; } }
    }
    public class DownloadHandlerBuffer : DownloadHandler { }

    public class UnityWebRequestAsyncOperation
    {
        public bool isDone { get; internal set; }
    }

    public class UnityWebRequest : IDisposable
    {
        private readonly string _url;
        private readonly string _method;
        private readonly System.Collections.Generic.Dictionary<string,string> _headers =
            new System.Collections.Generic.Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        private UploadHandler _upload;
        private DownloadHandler _download;
        private UnityWebRequestAsyncOperation _op;
        private long _responseCode;
        private string _error;
        private volatile bool _done;
        private int _timeout = 15;

        public UnityWebRequest() : this("", "GET") {}
        public UnityWebRequest(string u, string m) { _url = u ?? ""; _method = String.IsNullOrEmpty(m) ? "GET" : m; }

        public static UnityWebRequest Get(string u) { return new UnityWebRequest(u, "GET"); }
        public static UnityWebRequest Put(string u, byte[] b)
        {
            var r = new UnityWebRequest(u, "PUT");
            r.uploadHandler = new UploadHandlerRaw(b);
            r.downloadHandler = new DownloadHandlerBuffer();
            return r;
        }

        public UnityWebRequestAsyncOperation SendWebRequest()
        {
            if (_op != null) return _op;
            _op = new UnityWebRequestAsyncOperation();
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    var req = (HttpWebRequest)WebRequest.Create(_url);
                    req.Method = _method;
                    req.Timeout = Math.Max(1000, _timeout * 1000);
                    req.ReadWriteTimeout = Math.Max(1000, _timeout * 1000);
                    foreach (var h in _headers)
                    {
                        if (String.Equals(h.Key, "Content-Type", StringComparison.OrdinalIgnoreCase)) req.ContentType = h.Value;
                        else if (String.Equals(h.Key, "Accept", StringComparison.OrdinalIgnoreCase)) req.Accept = h.Value;
                        else if (String.Equals(h.Key, "User-Agent", StringComparison.OrdinalIgnoreCase)) req.UserAgent = h.Value;
                        else req.Headers[h.Key] = h.Value;
                    }
                    byte[] payload = _upload != null ? _upload.data : null;
                    if (payload != null && payload.Length > 0)
                    {
                        req.ContentLength = payload.Length;
                        using (Stream s = req.GetRequestStream()) s.Write(payload, 0, payload.Length);
                    }

                    using (var resp = (HttpWebResponse)req.GetResponse())
                    {
                        _responseCode = (long)resp.StatusCode;
                        using (var sr = new StreamReader(resp.GetResponseStream()))
                            if (_download != null) _download._text = sr.ReadToEnd();
                    }
                }
                catch (WebException ex)
                {
                    var resp = ex.Response as HttpWebResponse;
                    if (resp != null)
                    {
                        _responseCode = (long)resp.StatusCode;
                        try { using (var sr = new StreamReader(resp.GetResponseStream())) if (_download != null) _download._text = sr.ReadToEnd(); } catch {}
                    }
                    else _error = ex.Message;
                }
                catch (Exception ex) { _error = ex.Message; }
                finally
                {
                    _done = true;
                    if (_op != null) _op.isDone = true;
                }
            });
            return _op;
        }

        public void SetRequestHeader(string k, string v) { if (!String.IsNullOrEmpty(k)) _headers[k] = v ?? ""; }
        public string GetResponseHeader(string k) { return null; }
        public string method { get { return _method; } set {} }
        public string url { get { return _url; } }
        public int timeout { set { _timeout = value; } }
        public bool isDone { get { return _done; } }
        public long responseCode { get { return _responseCode; } }
        public string error { get { return _error; } }
        public UploadHandler uploadHandler { get { return _upload; } set { _upload = value; } }
        public DownloadHandler downloadHandler { get { return _download; } set { _download = value; } }
        public void Dispose() { _done = true; }
    }
}
