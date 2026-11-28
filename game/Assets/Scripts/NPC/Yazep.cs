using System;
using System.Collections.Generic;
using Omut.Core;
using Omut.Fishing;
using Omut.UI;

namespace Omut.NPC
{
    // Дед Язэп: появляется на мостках после того, как Хозяин Омута отпущен. Дарит свою удочку.
    public class Yazep : Npc
    {
        public override List<(string label, Action action)> ExtraOptions()
        {
            var list = new List<(string, Action)>();
            GameSession session = GameSession.Instance;
            if (session != null && !session.OwnsRod("mystic"))
                list.Add(("Взять двойную снасть «Хозяин»", () =>
                {
                    RodData rod = session.Database.FindRod("mystic");
                    session.GiveRod(rod, equip: false);
                    Notifications.Show("Дед подарил «Двойную снасть Хозяин»! Теперь она в сумке (B).", UiFactory.Theme.Gold);
                    GameEvents.RaisePlaySound("quest");
                }));
            return list;
        }
    }
}
