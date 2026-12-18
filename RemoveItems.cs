using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

class RemoveItems
{
    static string QueueSourceFile(string queue, string id)
    {
        int idPos = queue.IndexOf("\"id\":\"" + id + "\"", StringComparison.Ordinal);
        if (idPos < 0) throw new Exception("队列找不到 #" + id);
        int objectStart = queue.LastIndexOf('{', idPos), objectEnd = queue.IndexOf('}', idPos);
        string token = "\"sourceFile\":\"";
        int field = queue.IndexOf(token, objectStart, StringComparison.Ordinal);
        if (field < 0 || field > objectEnd) throw new Exception("队列找不到源文件 #" + id);
        int start = field + token.Length, end = queue.IndexOf('"', start);
        return queue.Substring(start, end - start).Trim().Replace("\\/", "/").Replace("/", "\\");
    }

    static string SetQueueValue(string queue, string id, string fieldName, string rawValue)
    {
        int idPos = queue.IndexOf("\"id\":\"" + id + "\"", StringComparison.Ordinal);
        if (idPos < 0) return queue;
        int objectStart = queue.LastIndexOf('{', idPos), objectEnd = queue.IndexOf('}', idPos);
        string token = "\"" + fieldName + "\":";
        int field = queue.IndexOf(token, objectStart, StringComparison.Ordinal);
        if (field < 0 || field > objectEnd) throw new Exception("队列找不到字段 " + fieldName + " #" + id);
        int start = field + token.Length, end = start;
        if (queue[start] == '"') { end = start + 1; while (end < objectEnd && queue[end] != '"') end++; end++; }
        else { while (end < objectEnd && queue[end] != ',' && queue[end] != '}') end++; }
        return queue.Substring(0, start) + rawValue + queue.Substring(end);
    }

    static void Main(string[] args)
    {
        string root = @"c:\Users\Lenovo\Desktop\场景";
        Dictionary<string, string> files = new Dictionary<string, string>
        {
            {"106",@"成品\树枝.png"},{"204",@"待放\短木柄.png"},{"205",@"待放\木杆.png"},
            {"87",@"成品\光滑圆石.png"},{"117",@"成品\小石子.png"},{"48",@"成品\干净药瓶.png"}
        };
        string itemPath = Path.Combine(root, @"道具\道具检查编辑器.html");
        string queuePath = Path.Combine(root, "助手修改队列.json"), queue = File.ReadAllText(queuePath, Encoding.UTF8);
        string text = File.ReadAllText(itemPath, Encoding.UTF8);
        foreach (string id in args)
        {
            string token = "{\"id\":\"" + id + "\"";
            int start = text.IndexOf(token, StringComparison.Ordinal);
            if (start < 0) throw new Exception("找不到待移除道具 #" + id);
            int next = text.IndexOf("},{\"id\":\"", start + token.Length, StringComparison.Ordinal);
            if (next < 0) throw new Exception("找不到下一个道具 #" + id);
            text = text.Remove(start, next - start + 2);
            string relative = files.ContainsKey(id) ? files[id] : QueueSourceFile(queue, id);
            string source = Path.Combine(root, @"道具\" + relative);
            string backupDir = Path.Combine(root, @"备份\道具排队修改_20261217\已移除");
            Directory.CreateDirectory(backupDir);
            string backup = Path.Combine(backupDir, Path.GetFileName(source));
            if (!File.Exists(backup)) File.Copy(source, backup);
            File.Delete(source);
            queue = SetQueueValue(queue, id, "removed", "true");
            queue = SetQueueValue(queue, id, "status", "\"已完成\"");
            Console.WriteLine("REMOVED #" + id);
        }
        if (args.Length > 0) File.WriteAllText(queuePath, queue, new UTF8Encoding(false));
        File.WriteAllText(itemPath, text, new UTF8Encoding(false));
        int baseStart = text.IndexOf("const BASE_ITEMS = [", StringComparison.Ordinal) + "const BASE_ITEMS = [".Length;
        int baseEnd = text.IndexOf("];\nconst baseById", baseStart, StringComparison.Ordinal);
        string baseText = text.Substring(baseStart, baseEnd - baseStart), idToken = "\"id\":\"";
        int remaining = 0, searchAt = 0;
        while ((searchAt = baseText.IndexOf(idToken, searchAt, StringComparison.Ordinal)) >= 0) { remaining++; searchAt += idToken.Length; }
        string encoded = WebUtility.HtmlEncode(text);
        string[] targets = { Path.Combine(root, "游戏制作管理台.html"), Path.Combine(root, @"发布\index.html") };
        foreach (string target in targets)
        {
            string page = File.ReadAllText(target, Encoding.UTF8);
            int iframe = page.IndexOf("<iframe id=\"itemsPage\"", StringComparison.Ordinal);
            string marker = "srcdoc=\"";
            int start = page.IndexOf(marker, iframe, StringComparison.Ordinal);
            if (iframe < 0 || start < 0) throw new Exception("找不到管理台道具页：" + target);
            start += marker.Length;
            int end = page.IndexOf('"', start);
            page = page.Substring(0, start) + encoded + page.Substring(end);
            page = new Regex("道具管理<span>\\d+</span>").Replace(page, "道具管理<span>" + remaining + "</span>");
            File.WriteAllText(target, page, new UTF8Encoding(false));
            Console.WriteLine("UPDATED " + target);
        }
    }
}
