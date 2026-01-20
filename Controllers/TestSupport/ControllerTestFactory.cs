using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using KvarteretBackend.Data;
using KvarteretBackend.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace KvarteretBackend.Controllers.TestSupport
{

internal static class ControllerTestFactory
{
    public static T CreateController<T>(Dictionary<string, Dictionary<string, object>>? serviceReturns = null)
        where T : class
    {
        var controllerType = typeof(T);
        foreach (var ctor in controllerType.GetConstructors())
        {
            if (TryBuildArgs(ctor, serviceReturns, out var args))
            {
                return (T)ctor.Invoke(args);
            }
        }

        throw new InvalidOperationException($"No usable constructor found for {controllerType.Name}");
    }

    private static bool TryBuildArgs(
        ConstructorInfo ctor,
        Dictionary<string, Dictionary<string, object>>? serviceReturns,
        out object[] args)
    {
        var parameters = ctor.GetParameters();
        args = new object[parameters.Length];

        for (var i = 0; i < parameters.Length; i++)
        {
            var paramType = parameters[i].ParameterType;

            if (paramType == typeof(KvarteretDbContext))
            {
                args[i] = CreateDbContext();
                continue;
            }

            if (paramType == typeof(UserManager<ApplicationUser>))
            {
                args[i] = CreateUserManager();
                continue;
            }

            if (paramType == typeof(IAuthorizationService))
            {
                args[i] = new Mock<IAuthorizationService>().Object;
                continue;
            }

            if (paramType == typeof(ILoggerFactory))
            {
                args[i] = LoggerFactory.Create(_ => { });
                continue;
            }

            if (paramType.IsInterface)
            {
                var key = paramType.FullName ?? paramType.Name;
                var returns = serviceReturns != null && serviceReturns.TryGetValue(key, out var map)
                    ? map
                    : new Dictionary<string, object>();
                args[i] = StubProxy.Create(paramType, returns);
                continue;
            }

            return false;
        }

        return true;
    }

    private static KvarteretDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<KvarteretDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new KvarteretDbContext(options);
    }

    private static UserManager<ApplicationUser> CreateUserManager()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        return new UserManager<ApplicationUser>(
            store.Object,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null);
    }
}

internal class StubProxy : DispatchProxy
{
    private readonly Dictionary<string, object> _returns = new();

    public static object Create(Type interfaceType, Dictionary<string, object> returns)
    {
        var proxy = (StubProxy)Create(interfaceType, typeof(StubProxy));
        foreach (var (key, value) in returns)
        {
            proxy._returns[key] = value;
        }
        return proxy;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        if (targetMethod == null)
        {
            return null;
        }

        if (_returns.TryGetValue(targetMethod.Name, out var value))
        {
            return value;
        }

        var returnType = targetMethod.ReturnType;
        if (returnType == typeof(Task))
        {
            return Task.CompletedTask;
        }

        if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>))
        {
            var genericType = returnType.GetGenericArguments()[0];
            var defaultValue = GetDefault(genericType);
            return typeof(Task)
                .GetMethod(nameof(Task.FromResult))!
                .MakeGenericMethod(genericType)
                .Invoke(null, new[] { defaultValue });
        }

        return GetDefault(returnType);
    }

    private static object? GetDefault(Type type)
    {
        return type.IsValueType ? Activator.CreateInstance(type) : null;
    }
}
}
