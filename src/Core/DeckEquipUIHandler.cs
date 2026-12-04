using UI;

namespace DeviceOfHermes;

/// <summary>A handler the deck equip ui</summary>
public class DeckEquipUIHandler
{
    /// <summary>On init by open</summary>
    public virtual void OnInit()
    {
    }

    /// <summary>On select unit</summary>
    public virtual void OnRefresh(UnitDataModel unit)
    {
    }

    /// <summary>On card inserted</summary>
    public virtual void OnInsertCard(DiceCardItemModel card)
    {
    }

    /// <summary>On card removed</summary>
    public virtual void OnRemoveCard(DiceCardItemModel card)
    {
    }

    /// <summary>card list UI</summary>
    public UIEquipDeckCardList? cardList;
}
