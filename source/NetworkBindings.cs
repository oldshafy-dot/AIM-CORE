using System;
namespace UnityEngine.Networking
{
    public class UploadHandler { public byte[] data; }
    public class UploadHandlerRaw : UploadHandler { public UploadHandlerRaw(byte[] b){data=b;} }
    public class DownloadHandler { public string text {get{return "";} } }
    public class DownloadHandlerBuffer : DownloadHandler { public DownloadHandlerBuffer(){} }

    public class UnityWebRequest:IDisposable
    {
        public UnityWebRequest() {}
        public UnityWebRequest(string u, string m) {}
        public static UnityWebRequest Get(string u){return null;}
        public static UnityWebRequest Put(string u,byte[] b){return null;}
        public UnityWebRequestAsyncOperation SendWebRequest(){return null;}
        public void SetRequestHeader(string k,string v){}
        public string GetResponseHeader(string k){return null;}
        public string method {get{return "";}set{}}
        public string url {get{return "";} }
        public int timeout {set{}}
        public bool isDone {get{return false;}}
        public long responseCode {get{return 0;}}
        public string error {get{return null;}}
        public UploadHandler uploadHandler {get;set;}
        public DownloadHandler downloadHandler {get;set;}
        public void Dispose(){}
    }
    public class UnityWebRequestAsyncOperation {}
}