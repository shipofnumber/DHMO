namespace DHMO.Utilities;

internal record class MethodParameters(params (int, Type)[] Values);

public static class PrivateChat
{
    public static Assembly? Plan17 { get; private set; }
    public static Type? PrivateChatManagerType { get; private set; }
    public static PropertyInfo? ManagerInstance { get; private set; }

    private static MethodInfo? registerChannelMethod;
    private static MethodInfo? registerPublicChannelMethod;

    public static void RegisterChannel(VColor color, VColor textfieldColor, string chatId, Func<string> localizedName, ILifespan lifespan, Func<bool> useChannelPredicate, Func<GamePlayer, GamePlayer, bool> canReceive, Action<string>? onSendMessage = null)
    {
        if (!TryResolveManager()) return;

        if (registerChannelMethod == null)
        {
            registerChannelMethod = FindMethod("Register", 8, new MethodParameters((3, typeof(Func<string>))));
            if (registerChannelMethod == null) return;
        }

        InvokeRegister(registerChannelMethod, [color, textfieldColor, chatId, localizedName, lifespan, useChannelPredicate, canReceive, onSendMessage]);
    }

    public static void RegisterPublicChannel(VColor color, VColor textfieldColor, string chatId, string localizedName, ILifespan lifespan, Func<bool> useChannelPredicate, bool donotSendMessage = false, Action<string>? onSendMessage = null)
    {
        if (!TryResolveManager()) return;

        if (registerPublicChannelMethod == null)
        {
            registerPublicChannelMethod = FindMethod(nameof(RegisterPublicChannel), 8);
            if (registerPublicChannelMethod == null) return;
        }

        InvokeRegister(registerPublicChannelMethod, [color, textfieldColor, chatId, localizedName, lifespan, useChannelPredicate, donotSendMessage, onSendMessage]);
    }

    private static bool TryResolveManager()
    {
        Plan17 ??= GetAddonAssembly("Plan17-Addon");
        if (Plan17 == null)
        {
            return false;
        }

        PrivateChatManagerType ??= Plan17.GetType("Plana.Core.API.PrivateChatManager");
        if (PrivateChatManagerType == null)
        {
            return false;
        }

        ManagerInstance ??= PrivateChatManagerType.GetProperty("Instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        return ManagerInstance != null;
    }

    private static MethodInfo? FindMethod(string methodName, int parameterCount, MethodParameters? methodParams = null)
    {
        foreach (var method in PrivateChatManagerType!.GetMethods())
        {
            if (method.Name != methodName || method.GetParameters().Length != parameterCount)
                continue;

            bool allParamMatch = true;
            if (methodParams != null)
            {
                var parameters = method.GetParameters();

                try
                {
                    for (int i = 0; i < methodParams.Values.Length; i++)
                    {
                        var index = methodParams.Values[i].Item1;

                        if (parameters[index].ParameterType != methodParams.Values[i].Item2)
                        {
                            allParamMatch = false;
                            break;
                        }
                    }
                }
                catch (IndexOutOfRangeException ex)
                {
                    DLog.Log($"Error checking method parameters for {methodName}: {ex}");
                    allParamMatch = false;
                }
            }

            if (allParamMatch)
            {
                return method;
            }
        }

        DLog.Log($"Method not found: {methodName}");
        return null;
    }

    private static void InvokeRegister(MethodInfo method, object?[] args)
    {
        var manager = ManagerInstance?.GetValue(null);
        if (manager == null)
        {
            return;
        }

        try
        {
            method.Invoke(manager, args);
        }
        catch (Exception ex)
        {
            DLog.Log($"Error invoking method {method.Name}: {ex}");
        }
    }

    internal static Assembly? GetAddonAssembly(string addonId) => Nebula.Scripts.AddonScriptManager.ScriptAssemblies.FirstOrDefault(a => a.Addon.Id.Equals(addonId))?.Assembly;
}