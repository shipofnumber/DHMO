using Nebula.Modules.Logging;

namespace DHMO.Modules;

public class MeetingButtonManager : AbstractModule<Virial.Game.Game>, IGameOperator
{
    public static MeetingButtonManager? Instance { get; private set; }

    static MeetingButtonManager() => DIManager.Instance.RegisterModule(() => new MeetingButtonManager());
    public MeetingButtonManager()
    {
        ModSingleton<MeetingButtonManager>.Instance = this;
        Instance = this;
    }

    public IEnumerable<MeetingTargetButton> TargetButtons => targetButtons;
    public IEnumerable<MeetingAbilityButton> AbilityButtons => abilityButtons;
    List<MeetingTargetButton> targetButtons = [];
    List<MeetingAbilityButton> abilityButtons = [];
    public CenteredGridArrange? CenteredGrid
    {
        get
        {
            if (field.AsBoolFast()) return field;
            else return null;
        }
        set;
    }

    protected override void OnInjected(Game container) => this.Register(container);

    internal void RegisterButton(MeetingAbilityButton button)
    {
        abilityButtons.Add(button);
    }

    internal void RegisterButton(MeetingTargetButton button)
    {
        targetButtons.Add(button);
    }

    internal void ReleaseButton(MeetingAbilityButton button)
    {
        abilityButtons.Remove(button);
    }

    internal void ReleaseButton(MeetingTargetButton button)
    {
        targetButtons.Remove(button);
    }

    void OnMeetingStart(MeetingStartEvent ev)
    {
        if (!MeetingHud.Instance.AsBoolFast(out var meetingHud)) return;

        var actionButtonsParent = new GameObject("ActionsButtonParent").AddComponent<CenteredGridArrange>();
        actionButtonsParent.transform.SetParent(meetingHud.MeetingAbilityButton.transform.parent, meetingHud.MeetingAbilityButton.transform.parent.AsBoolFast());
        actionButtonsParent.CellSize = new VVector2(0.7f, 0.7f);
        actionButtonsParent.transform.localPosition = new VVector3(0.5f, -2.2f, -10);
        meetingHud.MeetingAbilityButton.transform.SetParent(actionButtonsParent.transform);

        CenteredGrid = actionButtonsParent;

        foreach (var button in AbilityButtons)
        {
            try
            {
                button.CreateButton(CenteredGrid.transform);
            }
            catch (Exception ex)
            {
                DLog.Log(ex);
            }
        }
    }
}

public class MeetingAbilityButton : DependentLifespan, IGameOperator
{
    public Predicate<MeetingAbilityButton>? Availability { get; set; }
    public Predicate<MeetingAbilityButton>? Visibility { get; set; }
    public Action<MeetingAbilityButton>? OnClick { get; set; }
    public Image Image { get; private set; } = ModAbilityButtonImpl.VanillaKillImage;
    public VColor LabelColor { get; private set; } = VColor.Clear;
    public string? ButtonLabel { get; private set; } = "";

    public bool IsVisible => Visibility?.Invoke(this) ?? true && ModSingleton<HydrogenGameManager>.Instance.IsMeeting;
    public bool IsAvailable => IsVisible && IsAvailableUnsafe;
    private bool IsAvailableUnsafe => Availability?.Invoke(this) ?? true;

    private VirtualInput? keyCode { get; set; } = null;

    private ActionButton? VanillaButton
    {
        get
        {
            if (field.AsBoolFast()) return field;
            else return null;
        }
        set;
    }

    public MeetingAbilityButton()
    {
        MeetingButtonManager.Instance?.RegisterButton(this);

        if (MeetingHud.Instance.AsBoolFast() && !VanillaButton.AsBoolFast())
        {
            CreateButton(MeetingButtonManager.Instance?.CenteredGrid?.transform);
        }
    }

    void IGameOperator.OnReleased()
    {
        MeetingButtonManager.Instance?.ReleaseButton(this);

        VanillaButton?.Destroy();
    }

    internal void CreateButton(Transform? parent)
    {
        if (!MeetingHud.Instance.AsBoolFast() || !parent.AsBoolFast()) return;

        var vanillaButton = UnityEngine.Object.Instantiate(MeetingHud.Instance.MeetingAbilityButton, parent);
        vanillaButton.gameObject.transform.localScale = new VVector3(0.4704f, 0.4704f, 0.5904f);
        vanillaButton.buttonLabelText.transform.SetLocalZ(-0.001f);
        vanillaButton.OverrideText(ButtonLabel);
        
        if (LabelColor.ToUnityColor() != UColor.clear)
        {
            vanillaButton.buttonLabelText.SetSharedMaterial(AmongUsUtil.GetRolePrefab<ShapeshifterRole>()?.Ability.FontMaterial);
            vanillaButton.buttonLabelText.SetOutlineColor(LabelColor.ToUnityColor());
        }

        vanillaButton.SetInfiniteUses();
        vanillaButton.graphic.sprite = Image.GetSprite();

        var passiveButton = vanillaButton.GetComponent<PassiveButton>();
        passiveButton.OnClick = new UnityEngine.UI.Button.ButtonClickedEvent();
        passiveButton.OnClick.AddListener(() => DoClick());

        VanillaButton = vanillaButton;
        VanillaButton.PlayFlashOnce();
    }
    public void UpdateVisibility()
    {
        if (VanillaButton == null) return;

        try
        {
            //表示・非表示切替
            bool isVisible = IsVisible;
            VanillaButton.gameObject.SetActive(isVisible);

            //使用可能性切替
            if (IsAvailableUnsafe)
                VanillaButton.SetEnabled();
            else
            {
                VanillaButton.SetDisabled();
            }


        }
        catch (Exception exception)
        {
            NebulaLogger.Instance.Error("[At " + VanillaButton.buttonLabelText.text + "] " + exception.ToString());
        }
    }

    //private bool canUseByMouseClick = false;

    void OnHudUpdate(GameHudUpdateEvent ev)
    {
        UpdateVisibility();

        if (keyCode?.KeyDownInGame ?? false) DoClick();
        //if (subKeyCode?.KeyDownInGame ?? false) DoSubClick();
    }

    public MeetingAbilityButton DoClick()
    {
        if (VanillaButton == null) return this;

        if (!IsAvailable) return this;

        OnClick?.Invoke(this);
        return this;
    }

    /*public MeetingAbilityButton DoSubClick()
    {
        //見えないボタンは使用させない
        if (!IsVisible) return this;

        OnSubAction?.Invoke(this);
        return this;
    }*/

    public MeetingAbilityButton SetLabel(string translationKey)
    {
        ButtonLabel = Language.Translate("button.label." + translationKey);
        VanillaButton?.OverrideText(ButtonLabel);

        return this;
    }

    public MeetingAbilityButton SetColoredLabel(VColor color)
    {
        LabelColor = color;

        if (color.ToUnityColor() == UColor.clear)
        {
            VanillaButton?.buttonLabelText.material = AmongUsLLImpl.HudManagerBridge.UseButtonVanillaSettings[ImageNames.UseButton].FontMaterial;
            return this;
        }

        VanillaButton?.buttonLabelText.SetOutlineColor(color.ToUnityColor());

        return this;
    }

    public MeetingAbilityButton SetImage(Image image)
    {
        Image = image;
        VanillaButton?.graphic.sprite = image.GetSprite();

        return this;
    }
}

public class MeetingTargetButton : DependentLifespan, IGameOperator
{

}