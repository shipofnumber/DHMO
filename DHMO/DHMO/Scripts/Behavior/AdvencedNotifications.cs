using Il2CppInterop.Runtime.Injection;

namespace DHMO.Behaviour;

/*public class NotificationPopup(TextMeshPro tmPro, SpriteRenderer background, SpriteRenderer icon)
{
    public int Id { get; private set; }
    public TextMeshPro Text { get; private set; } = tmPro;
    public SpriteRenderer Background { get; private set; } = background;
    public SpriteRenderer Icon { get; private set; } = icon;

    private float duration = 5f;

    public void SetPopup(string text, UColor color, Sprite? icon = null)
    {
        Text.text = text;
        Background.color = color;
        Icon.sprite = icon;

        Id = text.Sum(c => c);
    }

    public void Update(float? deltaTime = null)
    {
        duration -= deltaTime ?? FastMethods.GetDeltaTimeFast();
    }

    public void SetDuration(float duration)
    {
        this.duration = duration;
    }

    public bool ShouldClear() => duration < 0f;

    public void Destroy()
    {
        Text.transform.parent.Destroy();
    }
}

public class AdvencedNotifications(nint ptr) : MonoBehaviour(ptr)
{
    static AdvencedNotifications() => ClassInjector.RegisterTypeInIl2Cpp<AdvencedNotifications>();

    public static AdvencedNotifications? Instance { get; private set; }
    public List<NotificationPopup> ActiveNotifications { get; private set; } = [];
    public GameObject notificationPrefab = null!;
    public Transform hudContent = null!;

    void Awake()
    {
        Instance = this;
        notificationPrefab = UnityEngine.Object.Instantiate(AmongUsLLImpl.HudManagerInstance.LobbyTimerExtensionUI.timerText.transform.parent.gameObject, transform);
        hudContent = HudContent.InstantiateStretchContent(NebulaAPI.CurrentGame!, "AdvancedNotifications", true, true);

        Transform text = notificationPrefab.transform.FindChild("WarningText");
        text.GetComponent<TimerTextTMP>().Destroy();
        text.name = "NotificationText";
        notificationPrefab.gameObject.SetActive(false);
    }

    void Update()
    {
        ActiveNotifications.LastOrDefault()?.Update();
        ActiveNotifications.Do(n =>
        {
            if (n.ShouldClear())
            {
                var obj = n.Text.transform.parent.gameObject;

                obj.transform.SetParent((UnityEngine.Transform?)null, true);
                StartCoroutine(DampedMove(obj.transform, new(-3.5334f, -0.6f, 0f)).WrapToIl2Cpp());
                ActiveNotifications.Remove(n);
            }
        });
        hudContent.gameObject.SetActive(ActiveNotifications.Count > 0);
    }

    public static IEnumerator DampedMove(Transform target, VVector3 destination, float damping = 1f)
    {
        while (UVector3.Distance(target.position, destination) > 0.001f)
        {
            float t = 1f - Mathn.Exp(-damping * FastMethods.GetDeltaTimeFast());
            target.position = VVector3.Lerp(target.position, destination, t);
            yield return null;
        }

        target.position = destination;
    }
}*/