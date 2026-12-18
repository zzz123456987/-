using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;

[DataContract]
public class AssistantQueueEntry
{
    [DataMember(Name = "id")] public string Id;
    [DataMember(Name = "name")] public string Name;
    [DataMember(Name = "note")] public string Note;
    [DataMember(Name = "previousNotes")] public List<string> PreviousNotes = new List<string>();
    [DataMember(Name = "removed")] public bool Removed;
    [DataMember(Name = "sourceFile")] public string SourceFile;
    [DataMember(Name = "review")] public string Review;
    [DataMember(Name = "shape")] public string Shape;
    [DataMember(Name = "w")] public int W;
    [DataMember(Name = "h")] public int H;
    [DataMember(Name = "actualWidth")] public int ActualWidth;
    [DataMember(Name = "actualHeight")] public int ActualHeight;
    [DataMember(Name = "cells")] public string[] Cells;
    [DataMember(Name = "status")] public string Status;
    [DataMember(Name = "createdAt")] public string CreatedAt;
    [DataMember(Name = "updatedAt")] public string UpdatedAt;
}

[DataContract]
public class AssistantQueueFile
{
    [DataMember(Name = "version")] public int Version = 1;
    [DataMember(Name = "items")] public List<AssistantQueueEntry> Items = new List<AssistantQueueEntry>();
}

[DataContract]
public class RecycleEntry
{
    [DataMember(Name = "id")] public string Id;
    [DataMember(Name = "name")] public string Name;
    [DataMember(Name = "note")] public string Note;
    [DataMember(Name = "previousNotes")] public List<string> PreviousNotes = new List<string>();
    [DataMember(Name = "sourceFile")] public string SourceFile;
    [DataMember(Name = "review")] public string Review;
    [DataMember(Name = "shape")] public string Shape;
    [DataMember(Name = "w")] public int W;
    [DataMember(Name = "h")] public int H;
    [DataMember(Name = "actualWidth")] public int ActualWidth;
    [DataMember(Name = "actualHeight")] public int ActualHeight;
    [DataMember(Name = "cells")] public string[] Cells;
    [DataMember(Name = "category")] public string Category;
    [DataMember(Name = "usable")] public string Usable;
    [DataMember(Name = "trait")] public string Trait;
    [DataMember(Name = "source")] public string Source;
    [DataMember(Name = "image")] public string Image;
    [DataMember(Name = "deletedAt")] public string DeletedAt;
}

[DataContract]
public class RecycleFile
{
    [DataMember(Name = "version")] public int Version = 1;
    [DataMember(Name = "items")] public List<RecycleEntry> Items = new List<RecycleEntry>();
}

[DataContract]
public class RecycleRestoreResponse
{
    [DataMember(Name = "ok")] public bool Ok;
    [DataMember(Name = "item")] public RecycleEntry Item;
}

public class GameManagerServer
{
    private static readonly string Root = @"c:\Users\Lenovo\Desktop\场景";
    private static readonly string ManagerPage = Path.Combine(Root, "游戏制作管理台.html");
    private static readonly string ItemPage = Path.Combine(Root, @"道具\道具检查编辑器.html");
    private static readonly string QueuePath = Path.Combine(Root, "助手修改队列.json");
    private static readonly object QueueLock = new object();
    private static readonly string RecyclePath = Path.Combine(Root, "回收站.json");
    private static readonly object RecycleLock = new object();

    private static AssistantQueueFile LoadQueue()
    {
        if (!File.Exists(QueuePath) || new FileInfo(QueuePath).Length == 0) return new AssistantQueueFile();
        using (FileStream stream = new FileStream(QueuePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AssistantQueueFile));
            AssistantQueueFile queue = serializer.ReadObject(stream) as AssistantQueueFile;
            return queue ?? new AssistantQueueFile();
        }
    }

    private static byte[] Serialize<T>(T value)
    {
        using (MemoryStream stream = new MemoryStream())
        {
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(T));
            serializer.WriteObject(stream, value);
            return stream.ToArray();
        }
    }

    private static void SaveQueue(AssistantQueueFile queue)
    {
        string temp = QueuePath + ".tmp";
        File.WriteAllBytes(temp, Serialize(queue));
        if (File.Exists(QueuePath)) File.Replace(temp, QueuePath, null);
        else File.Move(temp, QueuePath);
    }

    private static RecycleFile LoadRecycle()
    {
        if (!File.Exists(RecyclePath) || new FileInfo(RecyclePath).Length == 0) return new RecycleFile();
        using (FileStream stream = new FileStream(RecyclePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(RecycleFile));
            RecycleFile recycle = serializer.ReadObject(stream) as RecycleFile;
            return recycle ?? new RecycleFile();
        }
    }

    private static void SaveRecycle(RecycleFile recycle)
    {
        string temp = RecyclePath + ".tmp";
        File.WriteAllBytes(temp, Serialize(recycle));
        if (File.Exists(RecyclePath)) File.Replace(temp, RecyclePath, null);
        else File.Move(temp, RecyclePath);
    }

    private static int FindHeaderEnd(byte[] data, int length)
    {
        for (int i = 3; i < length; i++)
        {
            if (data[i - 3] == 13 && data[i - 2] == 10 && data[i - 1] == 13 && data[i] == 10) return i - 3;
        }
        return -1;
    }

    private static byte[] ReadRequest(NetworkStream stream)
    {
        using (MemoryStream memory = new MemoryStream())
        {
            byte[] buffer = new byte[8192];
            int headerEnd = -1;
            int contentLength = 0;
            bool parsed = false;
            while (true)
            {
                int read = stream.Read(buffer, 0, buffer.Length);
                if (read <= 0) break;
                memory.Write(buffer, 0, read);
                byte[] data = memory.GetBuffer();
                int length = (int)memory.Length;
                if (headerEnd < 0) headerEnd = FindHeaderEnd(data, length);
                if (headerEnd >= 0 && !parsed)
                {
                    string headers = Encoding.ASCII.GetString(data, 0, headerEnd);
                    string[] lines = headers.Split(new string[] { "\r\n" }, StringSplitOptions.None);
                    foreach (string line in lines)
                    {
                        if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                            int.TryParse(line.Substring(15).Trim(), out contentLength);
                    }
                    parsed = true;
                }
                if (parsed && length >= headerEnd + 4 + contentLength) return memory.ToArray();
                if (memory.Length > 10485760) throw new Exception("请求过大");
            }
            return null;
        }
    }

    private static void WriteResponse(NetworkStream stream, int statusCode, string statusText, string contentType, byte[] body)
    {
        string head = "HTTP/1.1 " + statusCode + " " + statusText + "\r\n" +
            "Content-Type: " + contentType + "\r\n" +
            "Content-Length: " + body.Length + "\r\n" +
            "Cache-Control: no-store\r\n" +
            "Access-Control-Allow-Origin: *\r\n" +
            "Access-Control-Allow-Methods: GET, POST, OPTIONS\r\n" +
            "Access-Control-Allow-Headers: Content-Type\r\n" +
            "Connection: close\r\n\r\n";
        byte[] headers = Encoding.ASCII.GetBytes(head);
        stream.Write(headers, 0, headers.Length);
        stream.Write(body, 0, body.Length);
    }

    private static void HandleClient(TcpClient client)
    {
        try
        {
            using (client)
            using (NetworkStream stream = client.GetStream())
            {
                byte[] request = ReadRequest(stream);
                if (request == null) return;
                int headerEnd = FindHeaderEnd(request, request.Length);
                if (headerEnd < 0) return;
                string headers = Encoding.ASCII.GetString(request, 0, headerEnd);
                string requestLine = headers.Split(new string[] { "\r\n" }, StringSplitOptions.None)[0];
                string[] parts = requestLine.Split(' ');
                if (parts.Length < 2) return;
                string method = parts[0].ToUpperInvariant();
                string path = parts[1].Split('?')[0];

                if (method == "OPTIONS" && path.StartsWith("/api/recycle-bin", StringComparison.OrdinalIgnoreCase))
                {
                    WriteResponse(stream, 200, "OK", "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"ok\":true}"));
                    return;
                }

                if (method == "GET" && path.Equals("/api/assistant-queue", StringComparison.OrdinalIgnoreCase))
                {
                    lock (QueueLock) WriteResponse(stream, 200, "OK", "application/json; charset=utf-8", Serialize(LoadQueue()));
                    return;
                }

                if (method == "POST" && path.Equals("/api/assistant-queue", StringComparison.OrdinalIgnoreCase))
                {
                    int bodyStart = headerEnd + 4;
                    string json = Encoding.UTF8.GetString(request, bodyStart, request.Length - bodyStart);
                    AssistantQueueEntry submitted;
                    using (MemoryStream body = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                    {
                        DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(AssistantQueueEntry));
                        submitted = serializer.ReadObject(body) as AssistantQueueEntry;
                    }
                    if (submitted == null || String.IsNullOrWhiteSpace(submitted.Id) || String.IsNullOrWhiteSpace(submitted.Note))
                    {
                        WriteResponse(stream, 400, "Bad Request", "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"ok\":false,\"error\":\"编号和备注不能为空\"}"));
                        return;
                    }
                    string now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    submitted.Status = "等待处理";
                    submitted.CreatedAt = now;
                    submitted.UpdatedAt = now;
                    lock (QueueLock)
                    {
                        AssistantQueueFile queue = LoadQueue();
                        AssistantQueueEntry existing = queue.Items.Find(x => String.Equals(x.Id, submitted.Id, StringComparison.Ordinal));
                        submitted.PreviousNotes = existing == null || existing.PreviousNotes == null ? new List<string>() : new List<string>(existing.PreviousNotes);
                        if (existing != null && !String.IsNullOrWhiteSpace(existing.Note) && !submitted.PreviousNotes.Contains(existing.Note))
                            submitted.PreviousNotes.Add(existing.Note);
                        queue.Items.RemoveAll(x => String.Equals(x.Id, submitted.Id, StringComparison.Ordinal));
                        queue.Items.Add(submitted);
                        SaveQueue(queue);
                        WriteResponse(stream, 200, "OK", "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"ok\":true}"));
                    }
                    Console.WriteLine("QUEUED #" + submitted.Id + " " + submitted.Name);
                    return;
                }

                if (method == "GET" && path.Equals("/api/recycle-bin", StringComparison.OrdinalIgnoreCase))
                {
                    lock (RecycleLock) WriteResponse(stream, 200, "OK", "application/json; charset=utf-8", Serialize(LoadRecycle()));
                    return;
                }

                if (method == "POST" && path.Equals("/api/recycle-bin/delete", StringComparison.OrdinalIgnoreCase))
                {
                    int bodyStart = headerEnd + 4;
                    string json = Encoding.UTF8.GetString(request, bodyStart, request.Length - bodyStart);
                    RecycleEntry submitted;
                    using (MemoryStream body = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                    {
                        DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(RecycleEntry));
                        submitted = serializer.ReadObject(body) as RecycleEntry;
                    }
                    if (submitted == null || String.IsNullOrWhiteSpace(submitted.Id))
                    {
                        WriteResponse(stream, 400, "Bad Request", "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"ok\":false,\"error\":\"编号不能为空\"}"));
                        return;
                    }
                    submitted.DeletedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                    lock (RecycleLock)
                    {
                        RecycleFile recycle = LoadRecycle();
                        recycle.Items.RemoveAll(x => String.Equals(x.Id, submitted.Id, StringComparison.Ordinal));
                        recycle.Items.Add(submitted);
                        SaveRecycle(recycle);
                        WriteResponse(stream, 200, "OK", "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"ok\":true}"));
                    }
                    Console.WriteLine("RECYCLED #" + submitted.Id + " " + submitted.Name);
                    return;
                }

                if (method == "POST" && path.Equals("/api/recycle-bin/restore", StringComparison.OrdinalIgnoreCase))
                {
                    int bodyStart = headerEnd + 4;
                    string json = Encoding.UTF8.GetString(request, bodyStart, request.Length - bodyStart);
                    RecycleEntry submitted;
                    using (MemoryStream body = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                    {
                        DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(RecycleEntry));
                        submitted = serializer.ReadObject(body) as RecycleEntry;
                    }
                    if (submitted == null || String.IsNullOrWhiteSpace(submitted.Id))
                    {
                        WriteResponse(stream, 400, "Bad Request", "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"ok\":false,\"error\":\"编号不能为空\"}"));
                        return;
                    }
                    lock (RecycleLock)
                    {
                        RecycleFile recycle = LoadRecycle();
                        RecycleEntry existing = recycle.Items.Find(x => String.Equals(x.Id, submitted.Id, StringComparison.Ordinal));
                        if (existing == null)
                        {
                            WriteResponse(stream, 404, "Not Found", "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"ok\":false}"));
                            return;
                        }
                        recycle.Items.Remove(existing);
                        SaveRecycle(recycle);
                        WriteResponse(stream, 200, "OK", "application/json; charset=utf-8", Serialize(new RecycleRestoreResponse { Ok = true, Item = existing }));
                    }
                    Console.WriteLine("RESTORED #" + submitted.Id);
                    return;
                }

                if (method == "GET")
                {
                    string file = path.Equals("/items", StringComparison.OrdinalIgnoreCase) || path.Equals("/items/", StringComparison.OrdinalIgnoreCase) ? ItemPage : ManagerPage;
                    WriteResponse(stream, 200, "OK", "text/html; charset=utf-8", File.ReadAllBytes(file));
                    return;
                }
                WriteResponse(stream, 405, "Method Not Allowed", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Method Not Allowed"));
            }
        }
        catch (Exception error)
        {
            Console.WriteLine("ERROR " + error.Message);
            try
            {
                using (NetworkStream stream = client.GetStream())
                    WriteResponse(stream, 500, "Internal Server Error", "application/json; charset=utf-8", Encoding.UTF8.GetBytes("{\"ok\":false}"));
            }
            catch { }
        }
    }

    public static void Main(string[] args)
    {
        if (!File.Exists(QueuePath)) SaveQueue(new AssistantQueueFile());
        int port = args.Length > 0 ? int.Parse(args[0]) : 8767;
        TcpListener listener = new TcpListener(IPAddress.Any, port);
        listener.Start();
        Console.WriteLine("READY http://127.0.0.1:" + port + "/");
        Console.WriteLine("QUEUE " + QueuePath);
        while (true)
        {
            TcpClient client = listener.AcceptTcpClient();
            ThreadPool.QueueUserWorkItem(_ => HandleClient(client));
        }
    }
}
