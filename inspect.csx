using UglyToad.PdfPig.Content;
using System.Reflection;

var t = typeof(IPdfImage);
foreach(var m in t.GetMembers())
    Console.WriteLine($"{m.MemberType}: {m.Name}");
