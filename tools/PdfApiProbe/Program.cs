using System;
using System.Linq;
using System.Reflection;
using PDFtoImage;
var t = typeof(Conversion);
Console.WriteLine("Conversion:");
foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Static).OrderBy(m => m.Name))
    Console.WriteLine("  " + m.ReturnType.Name + " " + m.Name + "(" + string.Join(", ", m.GetParameters().Select(p => p.ParameterType.Name + " " + p.Name + (p.HasDefaultValue ? "=" + (p.DefaultValue ?? "null") : ""))) + ")");
Console.WriteLine("RenderOptions:");
foreach (var p in typeof(RenderOptions).GetProperties()) Console.WriteLine("  " + p.PropertyType.Name + " " + p.Name);
