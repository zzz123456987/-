using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

class SyncItemImages
{
    static void UpdateNumber(ref string text, string id, string field, int value)
    {
        string idToken = "\"id\":\"" + id + "\"";
        int idPos = text.IndexOf(idToken, StringComparison.Ordinal);
        int nextId = text.IndexOf("\"id\":\"", idPos + idToken.Length, StringComparison.Ordinal);
        if (nextId < 0) nextId = text.Length;
        string token = "\"" + field + "\":";
        int fieldPos = text.IndexOf(token, idPos + idToken.Length, StringComparison.Ordinal);
        if (fieldPos < 0 || fieldPos >= nextId) throw new Exception("找不到字段 " + field + " #" + id);
        int start = fieldPos + token.Length, end = start;
        while (end < text.Length && Char.IsDigit(text[end])) end++;
        text = text.Substring(0, start) + value.ToString() + text.Substring(end);
    }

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
        try { Run(args); }
        catch (Exception ex) { Console.WriteLine("SYNC_ERROR " + ex.GetType().FullName + ": " + ex.Message); Environment.ExitCode = 1; }
    }

    static void Run(string[] args)
    {
        string root = @"c:\Users\Lenovo\Desktop\场景";
        Dictionary<string, string> files = new Dictionary<string, string>
        {
            {"14",@"成品\普通草药.png"},{"24",@"成品\崖边草药.png"},{"50",@"成品\完整草药.png"},{"32",@"成品\祛湿草药.png"},
            {"51",@"成品\干草药.png"},{"29",@"成品\水草.png"},{"110",@"成品\纤维草.png"},{"112",@"成品\芦苇.png"},
            {"35",@"成品\硬木.png"},{"75",@"成品\原木.png"},{"108",@"成品\树皮.png"},{"106",@"成品\树枝.png"},
            {"182",@"成品\木棍.png"},{"204",@"待放\短木柄.png"},{"205",@"待放\木杆.png"},{"183",@"待改\短木棒.png"},
            {"206",@"待放\细木柄.png"},{"42",@"成品\坚韧弓弦.png"},{"181",@"成品\绷带.png"},{"214",@"成品\碎布_大.png"},{"128",@"成品\骨片.png"},
            {"215",@"成品\普通兽皮_卷起.png"},{"73",@"成品\厚皮革.png"},{"20",@"成品\轻质皮条.png"},{"74",@"成品\润滑油.png"},
            {"8",@"成品\常见小零件.png"},{"65",@"成品\精巧扣件.png"},{"49",@"成品\蜂蜡.png"},{"137",@"成品\纸张.png"},
            {"4",@"成品\小陶瓶.png"},{"25",@"成品\晨露.png"},{"13",@"成品\林径简图.png"},{"15",@"成品\路标木牌.png"},{"85",@"成品\空蜜罐.png"}
        };
        string itemPath = Path.Combine(root, @"道具\道具检查编辑器.html");
        string queuePath = Path.Combine(root, "助手修改队列.json"), queue = File.ReadAllText(queuePath, Encoding.UTF8);
        string text = File.ReadAllText(itemPath, Encoding.UTF8);
        HashSet<string> recycled = new HashSet<string>();
        string recyclePath = Path.Combine(root, "回收站.json");
        if (File.Exists(recyclePath))
            foreach (Match match in Regex.Matches(File.ReadAllText(recyclePath, Encoding.UTF8), "\\\"id\\\"\\s*:\\s*\\\"([^\\\"]+)\\\"")) recycled.Add(match.Groups[1].Value);
        foreach (string id in args)
        {
            if (recycled.Contains(id)) { Console.WriteLine("SKIP_RECYCLED #" + id); continue; }
            string idToken = "\"id\":\"" + id + "\"";
            int idPos = text.IndexOf(idToken, StringComparison.Ordinal);
            if (idPos < 0) throw new Exception("找不到道具 #" + id);
            string imageToken = "\"image\":\"";
            int imagePos = text.IndexOf(imageToken, idPos + idToken.Length, StringComparison.Ordinal);
            int nextId = text.IndexOf("\"id\":\"", idPos + idToken.Length, StringComparison.Ordinal);
            if (imagePos < 0 || (nextId >= 0 && imagePos > nextId)) throw new Exception("找不到图片字段 #" + id);
            int start = imagePos + imageToken.Length, end = text.IndexOf('"', start);
            string relative = files.ContainsKey(id) ? files[id] : QueueSourceFile(queue, id);
            byte[] bytes = File.ReadAllBytes(Path.Combine(root, @"道具\" + relative));
            string data = "data:image/png;base64," + Convert.ToBase64String(bytes);
            text = text.Substring(0, start) + data + text.Substring(end);
            using (Bitmap bitmap = new Bitmap(new MemoryStream(bytes)))
            {
                UpdateNumber(ref text, id, "actualWidth", bitmap.Width);
                UpdateNumber(ref text, id, "actualHeight", bitmap.Height);
                queue = SetQueueValue(queue, id, "actualWidth", bitmap.Width.ToString());
                queue = SetQueueValue(queue, id, "actualHeight", bitmap.Height.ToString());
                queue = SetQueueValue(queue, id, "status", "\"已完成\"");
            }
            Console.WriteLine("IMAGE #" + id);
        }
        File.WriteAllText(itemPath, text, new UTF8Encoding(false));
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
            File.WriteAllText(target, page, new UTF8Encoding(false));
            Console.WriteLine("UPDATED " + target);
        }
        if (args.Length > 0) File.WriteAllText(queuePath, queue, new UTF8Encoding(false));
    }
}
