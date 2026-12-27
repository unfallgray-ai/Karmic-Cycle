using System;
using KarmicCycle.Core;
using KarmicCycle.Core.Inventory;
using UnityEngine;

namespace KarmicCycle.Presentation
{
    // 旧场景保留原脚本 GUID、角色编号和练习用调速键。
    public sealed class MovementLab : JourneyRuntime
    {
        protected override bool IsLab => true;
        protected override string PlayerDefinition => "test.hero";

        protected override void SeedSupplies(GameSession session)
        {
            session.PlaceItem(Guid.NewGuid(), "lab.herb", ItemSpec.Herb, Grade.Fine, 6, new GroundPoint(-850, 350));
            session.PlaceItem(Guid.NewGuid(), "lab.food", ItemSpec.Food, Grade.Common, 3, new GroundPoint(350, -1100));
            session.PlaceItem(Guid.NewGuid(), "lab.sword", ItemSpec.Sword, Grade.Common, 1, new GroundPoint(1150, 950));
            session.PlaceItem(Guid.NewGuid(), "lab.ore", ItemSpec.Ore, Grade.Common, 2, new GroundPoint(-2500, -2100));
        }

        protected override void HandleLabTime()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) Game.SetTimeRate(60);
            if (Input.GetKeyDown(KeyCode.Alpha2)) Game.SetTimeRate(600);
            if (Input.GetKeyDown(KeyCode.Alpha3)) Game.SetTimeRate(3600);
            if (Input.GetKeyDown(KeyCode.Y)) Game.AdvanceTime(3 * Core.Chronology.WorldCalendar.Month);
        }
    }
}
