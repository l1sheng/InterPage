using System;
using System.Linq;
using System.Reflection;
using UglyToad.PdfPig;
var asm = typeof(PdfDocument).Assembly;
foreach (var name in new[]{"UglyToad.PdfPig.Content.Page","UglyToad.PdfPig.Content.Letter","UglyToad.PdfPig.Content.Word","UglyToad.PdfPig.Core.PdfRectangle","UglyToad.PdfPig.Core.PdfPoint"})
{
 var t=asm.GetType(name); Console.WriteLine("TYPE "+name+" "+(t==null?"NOTFOUND":t.FullName));
 if(t==null) continue;
 foreach(var p in t.GetProperties(BindingFlags.Public|BindingFlags.Instance)) Console.WriteLine("  P "+p.PropertyType.Name+" "+p.Name);
}
