using UnityEngine;
using UnityEngine.UI;

public sealed class InventorySkillTree : MonoBehaviour
{
    [SerializeField] private GameObject skillTree;
    [SerializeField] private GameObject heroPanel;
    [SerializeField] private Image portrait;

    private bool returnToInventory;
    private bool returnToHeroPanel;

    public void Open()
    {
        var state = MainStates.instance;
        if (state == null || !state.HasMain() || skillTree.activeSelf) return;
        if (!state.curObjs.TryGetValue("cur_hero", out var hero) || hero?.it != ItemType.monster)
            hero = state.mainPlayer.inventory.Find(item => item?.it == ItemType.monster);
        if (hero == null) return;

        var resources = ResourceHolder.instance;
        portrait.sprite = resources != null ? resources.GetAva(hero.dbID) : null;
        portrait.enabled = portrait.sprite != null;
        returnToInventory = true;
        returnToHeroPanel = heroPanel.activeSelf;
        gameObject.SetActive(false);
        heroPanel.SetActive(false);
        skillTree.GetComponent<SkillTreeProgress>()?.SetHero(hero);
        skillTree.SetActive(true);
    }

    public void Close()
    {
        skillTree.SetActive(false);
        if (!returnToInventory) return;

        returnToInventory = false;
        gameObject.SetActive(true);
        heroPanel.SetActive(returnToHeroPanel);
    }
}
