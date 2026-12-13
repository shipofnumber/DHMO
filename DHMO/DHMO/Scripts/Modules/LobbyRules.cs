namespace DHMO.Modules;

public record LobbyRule
{
    public string Title { get; set; }
    public string Content { get; set; }

    public LobbyRule(string title, string content)
    {
        Title = title;
        Content = content;
    }
}

public class RuleManager : AbstractModule<Virial.Game.Game>, IGameOperator
{
    public static RuleManager? Instance { get; private set; }

    static RuleManager() => DIManager.Instance.RegisterModule(() => new RuleManager());

    private static readonly DataSaver dataSaver = new("LobbyRules");
    private static readonly StringDataEntry currentRuleDataEntry = new("CurrentRule", dataSaver, "Empty");
    private static readonly RuleDataEntry ruleDataEntry = new("Rules", dataSaver, []);

    public static bool IsShown => RuleHelper.IsShown;
    public static LobbyRule[] AllRules => ruleDataEntry.Value;

    public LobbyRule? CurrentRule { get; private set; }

    public RuleManager()
    {
        if (AmongUsLLImpl.TryGetAmongUsClientInstance(out var client) && client.AmHost)
        {
            var currentData = currentRuleDataEntry.Value;
            var currentRule = ruleDataEntry.Value.FirstOrDefault(r => r.Title == currentData);

            if (currentRule == null)
            {
                currentRuleDataEntry.Value = "Empty";
                CurrentRule = null;
            }
            else
            {
                CurrentRule = currentRule;
            }
        }

        Instance = this;
    }

    protected override void OnInjected(Game container) => this.Register(container);

    [OnlyHost]
    void OnLobbyDestroy(LobbyDestroyEvent ev)
    {
        if (CurrentRule == null) return;

        RuleHelper.RpcShowRule.Invoke((AmongUsLLImpl.AmongUsClientInstance.HostId, 0, CurrentRule.Title, CurrentRule.Content, true));
    }

    public static void EditRule(LobbyRule rule, string content)
    {
        rule.Content = content;
        UpdateRule();
    }

    public static void UpdateRule() => ruleDataEntry.Value = ruleDataEntry.Value;

    public static void AddRule(LobbyRule rule)
    {
        List<LobbyRule> rules = [.. ruleDataEntry.Value];
        rules.Add(rule);
        ruleDataEntry.Value = [.. rules];
    }

    public bool RemoveRule(LobbyRule rule)
    {
        List<LobbyRule> rules = [.. ruleDataEntry.Value];
        int index = rules.IndexOf(rule);
        if (index < 0) return false;

        rules.RemoveAt(index);

        if (rules.Count == 0)
        {
            SetCurrentRule(null);
        }
        else
        {
            int fallback = index == 0 ? 0 : index - 1;
            SetCurrentRule(rules[Math.Clamp(fallback, 0, rules.Count - 1)]);
        }

        ruleDataEntry.Value = [.. rules];
        return true;
    }

    public void SetCurrentRule(LobbyRule? rule)
    {
        CurrentRule = rule;
        currentRuleDataEntry.Value = rule?.Title ?? "Empty";
    }
}

[NebulaRPCHolder]
public static class RuleHelper
{
    private static MetaScreen? lastWindow;
    internal static bool IsShown => lastWindow.AsBoolFast();

    public static RemoteProcess<(int host, byte target, string title, string content, bool sendAll)> RpcShowRule = new("ShowRule", (message, _) =>
    {
        if (AmongUsLLImpl.AmongUsClientInstance.HostId != message.host || (AmongUsLLImpl.LocalPlayer.PlayerId != message.target && !message.sendAll)) return;

        if (!message.sendAll) GenerateClientRuleScreen(message.title, message.content);
        else RuleManager.Instance?.SetCurrentRule(new LobbyRule(message.title, message.content));
    });

    public static RemoteProcess<byte> RpcRequestRule = new("RequestRule", (requester, _) =>
    {
        if (!AmongUsLLImpl.AmongUsClientInstance.AmHost) return;

        var currentRule = RuleManager.Instance?.CurrentRule;
        RpcShowRule.Invoke((AmongUsLLImpl.LocalPlayer.OwnerId, requester, currentRule?.Title ?? "", GetLobbyRuleContent(currentRule), false));
    });

    static MetaScreen GetWindow() => MetaScreen.GenerateWindow(new VVector2(7.5f, 4.6f), AmongUsLLImpl.HudManagerInstance.transform, new VVector3(0f, 0f, -200f), true, false, true, BackgroundSetting.Modern);

    private static List<GUIWidget> GetRuleWidgets(string title, bool showHost = true)
    {
        List<GUIWidget> widgets = [];
        widgets.Add(NebulaAPI.GUI.HorizontalMargin(7f));
        widgets.Add(NebulaAPI.GUI.RawText(GUIAlignment.Top, AttributeAsset.OverlayTitle, title.Sized(200)));

        if (showHost)
        {
            var host = AmongUsLLImpl.AmongUsClientInstance.GetHost().Character;
            var hostName = $"<b>{Language.Translate("ui.lobbyRules.host")}</b>: <b>{host.Data.DefaultOutfit.PlayerName}</b>";

            widgets.Add(NebulaAPI.GUI.RawText(GUIAlignment.Top, AttributeAsset.DocumentBold, hostName));
        }

        return widgets;
    }

    internal static void GenerateClientRuleScreen(string? title, string? content)
    {
        if (title == null || title == "Empty") { DebugScreen.Push(Language.Translate("ui.lobbyRules.noTextError"), 1f); return; }

        MetaScreen window = GetWindow();
        var widgets = GetRuleWidgets(title);
        widgets.Add(NebulaAPI.GUI.VerticalMargin(0.15f));
        widgets.Add(NebulaAPI.GUI.RawText(GUIAlignment.Center, AttributeAsset.DocumentStandard, $"<size=130%>{content}</size>"));
        var scrollView = NebulaAPI.GUI.ScrollView(GUIAlignment.Center, new(7.2f, 3.5f), "ClientRuleScroller", NebulaAPI.GUI.VerticalHolder(GUIAlignment.Left, widgets), out _);

        window.SetWidget(scrollView, out _);
    }

    internal static void GenerateHostRuleScreen(LobbyRule rule)
    {
        MetaScreen window = GetWindow();
        var widgets = GetRuleWidgets(rule.Title, false);

        var backButton = GetSmallButtonWidget(GUIAlignment.TopLeft, clickable =>
        {
            GenerateRuleManagementScreen();
            window.CloseScreen();
        }, "ui.lobbyRules.back");

        var inputField = new GUITextField(GUIAlignment.Center, new Virial.Compat.Size(6.5f, 7f))
        {
            IsSharpField = false,
            MaxLines = 25,
            FontSize = 1.7f,
            DefaultText = GetLobbyRuleContent(rule, true),
            HintText = Language.Translate("ui.lobbyRules.input").Color(VColor.Gray)
        };

        Nebula.Behavior.TextField? field = inputField.Artifact.FirstOrDefault();

        var pasteButton = GetSmallButtonWidget(GUIAlignment.Top, clickable =>
        {
            string clipboard = Helpers.GetClipboardString();
            var field = inputField.Artifact.FirstOrDefault();

            field?.InputText(clipboard);
            field?.ShowCursor();
            field?.UpdateTextMesh();
        }, "ui.lobbyRules.paste");

        var confirmButton = GetSmallButtonWidget(GUIAlignment.TopRight, clickable =>
        {
            var field = inputField.Artifact.FirstOrDefault();
            var text = field?.Text ?? "";
            if (string.IsNullOrEmpty(text))
            {
                field?.SetHint(Language.Translate("ui.lobbyRules.fieldEmpty").Color(VColor.Red.RGBMultiplied(0.7f)).Bold());
                return;
            }
            RuleManager.EditRule(rule, text);
            GenerateRuleManagementScreen();
            window.CloseScreen();
        }, "ui.lobbyRules.confirmation");

        widgets.Add(NebulaAPI.GUI.HorizontalHolder(GUIAlignment.Top, backButton, pasteButton, confirmButton));
        widgets.Add(inputField);

        var scrollView = NebulaAPI.GUI.ScrollView(GUIAlignment.Center, new(7.4f, 3.8f), "HostRuleScroller", NebulaAPI.GUI.VerticalHolder(GUIAlignment.Center, widgets), out var artifact);

        window.SetWidget(scrollView, out _);
    }

    internal static void GenerateRuleManagementScreen()
    {
        var window = GetWindow();
        lastWindow = window;

        List<Virial.Media.GUIWidget> widgets = [];
        widgets.Add(NebulaAPI.GUI.HorizontalMargin(7f));

        string currentTitle = Language.Translate("ui.lobbyRule.currentRule").Replace("%RULE%", RuleManager.Instance?.CurrentRule?.Title ?? Language.Translate("ui.lobbyRules.none"));

        widgets.Add(NebulaAPI.GUI.RawText(GUIAlignment.Center, AttributeAsset.OverlayTitle, Language.Translate("ui.lobbyRules").Sized(200)));
        widgets.Add(NebulaAPI.GUI.RawText(GUIAlignment.Center, AttributeAsset.OverlayTitle, currentTitle.Sized(80)));
        widgets.Add(NebulaAPI.GUI.VerticalMargin(0.1f));

        foreach (var rule in RuleManager.AllRules)
        {
            bool isCurrent = rule == RuleManager.Instance?.CurrentRule;

            widgets.Add(NebulaAPI.GUI.HorizontalHolder(Virial.Media.GUIAlignment.Center,
        new NoSGUIFramed(GUIAlignment.Left, NebulaAPI.GUI.VerticalHolder(GUIAlignment.Left, NebulaAPI.GUI.HorizontalMargin(4.7f), NebulaAPI.GUI.RawText(GUIAlignment.Left, AttributeAsset.DocumentBold, rule.Title)),
        new(0.1f, 0.1f), isCurrent ? Virial.Color.White.AlphaMultiplied(0.3f) : new(0.3f, 0.3f, 0.3f, 0.2f))
        {
            OnClicked = () =>
            {
                window.CloseScreen();
                GenerateHostRuleScreen(rule);
            }
        }, GetSmallButtonWidget(GUIAlignment.Right, clickable =>
        {
            RuleManager.Instance?.SetCurrentRule(rule);
            window.CloseScreen();
            NotificationExtension.RpcAddLobbyNotification.Invoke(("SendLobbyRulesMessage", Language.Translate("ui.lobbyRules.setRule").Replace("%RULE%", rule.Title), VColor.Clear, 0, true));
        }, "ui.lobbyRules.set")
        , GetSmallButtonWidget(GUIAlignment.Right, clickable =>
        {
            RuleManager.Instance?.RemoveRule(rule);
            GenerateRuleManagementScreen();
            window.CloseScreen();
        }, "ui.lobbyRules.delete")));
        }
        
        if (RuleManager.AllRules.Length <= 0)
        {
            widgets.Add(NebulaAPI.GUI.RawText(GUIAlignment.Center, NebulaAPI.GUI.GetAttribute(AttributeAsset.OptionsDetailInSelectionWindow), Language.Translate("ui.lobbyRules.noAnyRule").Color(VColor.Gray)));
        }

        widgets.Add(NebulaAPI.GUI.VerticalMargin(0.05f));
        widgets.Add(NebulaAPI.GUI.LocalizedButton(GUIAlignment.Bottom, AttributeAsset.OverlayTitle, "ui.lobbyRules.create", clickable =>
        {
            var screen = MetaScreen.GenerateWindow(new VVector2(4.75f, 1.26f), AmongUsLLImpl.HudManagerBridge.MyTransform, new VVector3(0f, 0f, 0f), true, false, true);
            var attr = NebulaAPI.GUI.GetAttribute(Virial.Text.AttributeAsset.OptionsTitleShortest);

            var fixButtonAttr = NebulaAPI.GUI.GetAttribute(Virial.Text.AttributeAsset.CenteredBoldFixed);
            Virial.Text.TextAttribute shareButtonAttr = new(fixButtonAttr) { Size = new(0.9f, 0.22f) };

            string title = "";

            Virial.Media.GUIWidget RuleEditor(string translationKey, Action<string> enterAction) => NebulaAPI.GUI.HorizontalHolder(Virial.Media.GUIAlignment.Left, NebulaAPI.GUI.LocalizedText(Virial.Media.GUIAlignment.Left, attr, translationKey), GetTextField(enterAction));
            var widget = NebulaAPI.GUI.VerticalHolder(Virial.Media.GUIAlignment.Top,
                RuleEditor("ui.lobbyRules.create.title", t => title = t),
                NebulaAPI.GUI.VerticalMargin(0.01f),
                NebulaAPI.GUI.LocalizedButton(Virial.Media.GUIAlignment.Center, NebulaAPI.GUI.GetAttribute(Virial.Text.AttributeAsset.CenteredBoldFixed), "ui.dialog.confirmation", _ =>
                {
                    Nebula.Behavior.TextField.LoseAllFocus();

                    if (RuleManager.AllRules.FirstOrDefault(r => r.Title == title) is { } rule)
                    {
                        screen.CloseScreen();
                        window.CloseScreen();
                        GenerateHostRuleScreen(rule);

                        return;
                    }

                    var newRule = new LobbyRule(title, "");
                    RuleManager.AddRule(newRule);

                    screen.CloseScreen();
                    window.CloseScreen();
                    GenerateHostRuleScreen(newRule);
                })
                );

            screen.SetWidget(widget, out _);
        }));

        var scrollView = NebulaAPI.GUI.ScrollView(GUIAlignment.Center, new(7.4f, 3.2f), "RuleManagementScroller", NebulaAPI.GUI.VerticalHolder(GUIAlignment.Center, widgets), out _);
        window.SetWidget(scrollView, out _);
    }

    static GUIModernButton GetSmallButtonWidget(GUIAlignment alignment, Action<GUIClickable> click, string translationKey)
    {
        return new GUIModernButton(alignment, AttributeAsset.OptionsButtonMedium, new TranslateTextComponent(translationKey))
        {
            OnClick = clickable => click(clickable)
        };
    }

    static Virial.Media.GUIWidget GetTextField(Action<string> action)
    {
        GUITextField field = null!;
        var t = "";

        bool OnEnter(string text)
        {
            if (text == "")
            {
                field.Artifact.Do(a =>
                {
                    a.SetText("");
                    a.SetHint(Language.Translate("ui.lobbyRules.fieldEmpty").Color(VColor.Red.RGBMultiplied(0.5f)));
                });
                return false;
            }

            t = text;
            action.Invoke(t);
            return true;
        }
        field = new GUITextField(Virial.Media.GUIAlignment.Left, new(3f, 0.33f))
        {
            IsSharpField = false,
            DefaultText = "",
            EnterAction = OnEnter,
            LostFocusAction = (text) => OnEnter(text),
            MaxLines = 1,
            WithMaskMaterial = false,
        };

        return NebulaAPI.GUI.HorizontalHolder(GUIAlignment.Left, field);
    }

    public static string GetLobbyRuleContent(LobbyRule? rule, bool isHost = false)
    {
        if (rule == null) return "";

        var content = rule.Content;
        return isHost ? content : content.Replace("\r\n", "\n").Replace("\r", "\n");
    }
}
