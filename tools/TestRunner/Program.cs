using System;
using System.Linq;
using System.Reflection;

var assembly = Assembly.Load("InterPage.UnitTest");
var passed = 0;
var failed = 0;

foreach (var type in assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract))
{
    foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
    {
        var isFact = method.GetCustomAttributes(false)
            .Any(a => a.GetType().Name == "FactAttribute");
        if (!isFact)
        {
            continue;
        }

        try
        {
            var instance = Activator.CreateInstance(type);
            method.Invoke(instance, null);
            passed++;
            Console.WriteLine($"PASS {type.Name}.{method.Name}");
        }
        catch (Exception exception)
        {
            failed++;
            var actual = exception is TargetInvocationException { InnerException: not null }
                ? exception.InnerException
                : exception;
            Console.WriteLine($"FAIL {type.Name}.{method.Name}: {actual!.Message}");
        }
    }
}

Console.WriteLine($"passed={passed} failed={failed}");
return failed == 0 ? 0 : 1;
