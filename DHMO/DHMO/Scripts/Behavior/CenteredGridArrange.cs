using Il2CppInterop.Runtime.Injection;

namespace DHMO.Behaviour;

public class CenteredGridArrange(nint ptr) : MonoBehaviour(ptr)
{
    static CenteredGridArrange() => ClassInjector.RegisterTypeInIl2Cpp<CenteredGridArrange>();

    public VVector2 CellSize;
    public int MaxColumns = 6;
    public float SmoothTime = 0.15f;

    private List<Transform> cells = [];
    private List<VVector3> targetPositions = [];
    private static List<Transform> currentChildren = [];
    private bool isFirstArrangement = true;

    void Start()
    {
        cells = [];
        targetPositions = [];
        GetChildsActive();
        CheckCurrentChildren();
    }

    void LateUpdate()
    {
        CheckCurrentChildren();
        UpdateSmoothMove();
    }

    private void UpdateSmoothMove()
    {
        if (cells.Count == 0) return;

        float t = SmoothTime <= 0f ? 1f : 1f - Mathf.Exp(-Time.deltaTime / SmoothTime);

        for (int i = 0; i < cells.Count; i++)
        {
            Transform cell = cells[i];
            if (cell == null || !cell.gameObject.activeSelf) continue;

            VVector3 current = cell.position;
            VVector3 target = targetPositions[i];

            float dx = target.x - current.x;
            float dy = target.y - current.y;

            if (dx * dx + dy * dy < 0.00001f)
            {
                cell.position = target;
            }
            else
            {
                cell.position = new VVector3(
                    current.x + dx * t,
                    current.y + dy * t,
                    target.z);
            }
        }
    }

    private void CheckCurrentChildren()
    {
        GetChildsActive();
        if (cells.SequenceEqual(currentChildren))
            return;
        cells.Clear();
        foreach (Transform currentChild in currentChildren)
            cells.Add(currentChild);
        ArrangeChilds();
    }

    private void GetChildsActive()
    {
        currentChildren.Clear();
        foreach (var obj in transform)
        {
            var child = obj.TryCast<Transform>();
            if (!child.AsBoolFast(out var c)) continue;
            if (c.gameObject.activeSelf)
            {
                currentChildren.Add(c);
            }
        }
    }

    private void ArrangeChilds()
    {
        targetPositions.Clear();
        if (cells.Count <= 0) return;

        int totalRows = Mathn.CeilToInt((float)cells.Count / MaxColumns);
        float totalHeight = (totalRows - 1) * CellSize.y;
        float startY = transform.position.y + totalHeight * 0.5f;

        for (int index = 0; index < cells.Count; ++index)
        {
            int row = index / MaxColumns;
            int rowStartIndex = row * MaxColumns;
            int itemsInRow = Mathn.Min(MaxColumns, cells.Count - rowStartIndex);
            int col = index - rowStartIndex;
            float rowWidth = (itemsInRow - 1) * CellSize.x;
            float startX = transform.position.x - rowWidth * 0.5f;
            float x = startX + col * CellSize.x;
            float y = startY - row * CellSize.y;

            targetPositions.Add(new VVector3(x, y, cells[index].position.z));
        }

        if (isFirstArrangement)
        {
            for (int i = 0; i < cells.Count; i++)
                cells[i].position = targetPositions[i];
            isFirstArrangement = false;
        }
    }
}
