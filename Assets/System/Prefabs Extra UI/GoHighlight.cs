using UnityEngine;

[RequireComponent(typeof(CanvasGroup))]
public class GoHighlight : MonoBehaviour
{
    private ObjHolder holder;
    private CanvasGroup group;

    private void OnEnable()
    {
        group = GetComponent<CanvasGroup>();
        holder = GetComponentInParent<ObjHolder>();
        Refresh();
    }

    private void LateUpdate() => Refresh();

    private void Refresh()
    {
        var state = MainStates.instance;
        bool selected = holder && holder.obj != null && state != null &&
            state.curObjs.TryGetValue("cur_hero", out var hero) && hero == holder.obj;
        group.alpha = selected ? 1f : 0f;
    }
}
