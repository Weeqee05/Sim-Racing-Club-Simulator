using System;
using System.Collections.Generic;

namespace Club
{
    public enum Delivery { None, InTransit, Box, Kit }

    // Zero preserves legacy XML stations and all in-flight S1 orders.
    public enum Equipment { Standard, Pending, DirectDrive }

    // Integer quarter-metres ensure identical collision bounds after a save/load.
    public struct Station
    {
        public int x, z, turns;
        public Equipment equipment;
        public Station(int x, int z, int turns)
        {
            equipment = Equipment.Standard;
            this.x = x;
            this.z = z;
            this.turns = turns;
        }

        public int HalfWidth => turns % 2 == 0 ? 2 : 4;
        public int HalfDepth => turns % 2 == 0 ? 4 : 2;
        public bool InsideHall => turns >= 0 && turns < 4
            && x >= -3 + HalfWidth && x <= 15 - HalfWidth
            && z >= -6 + HalfDepth && z <= 8 - HalfDepth;

        public bool Overlaps(Station other) =>
            Math.Abs(x - other.x) < HalfWidth + other.HalfWidth + 1 &&
            Math.Abs(z - other.z) < HalfDepth + other.HalfDepth + 1;
    }

    public sealed partial class ClubState
    {
        public const int Budget = 5000, Price = 2000, UpgradePrice = 1800;
        public int version;
        public int money;
        public Delivery delivery;
        public List<Station> stations = new List<Station>();

        public static ClubState NewGame() => new ClubState { version = 1, money = Budget };
        public bool CanOrder => delivery == Delivery.None && money >= Price;

        public int NextUpgrade => stations.FindIndex(s => s.equipment == Equipment.Standard);

        public bool Upgrade(int index)
        {
            if (index < 0 || index >= stations.Count || money < UpgradePrice ||
                stations[index].equipment != Equipment.Standard) return false;
            money -= UpgradePrice;
            SetEquipment(index, IsBusy(index) ? Equipment.Pending : Equipment.DirectDrive);
            return true;
        }

        void SetEquipment(int index, Equipment equipment)
        {
            var station = stations[index];
            station.equipment = equipment;
            stations[index] = station;
        }

        public bool Order()
        {
            if (!CanOrder) return false;
            money -= Price;
            delivery = Delivery.InTransit;
            return true;
        }

        public bool Receive()
        {
            if (delivery != Delivery.InTransit) return false;
            delivery = Delivery.Box;
            return true;
        }

        public bool Unpack()
        {
            if (delivery != Delivery.Box) return false;
            delivery = Delivery.Kit;
            return true;
        }

        public bool CanPlace(Station spot) => delivery == Delivery.Kit &&
            spot.equipment == Equipment.Standard && spot.InsideHall && !stations.Exists(spot.Overlaps);

        public bool Place(Station spot)
        {
            if (!CanPlace(spot)) return false;
            stations.Add(spot);
            delivery = Delivery.None;
            return true;
        }

        public bool Valid()
        {
            if (version != 1 || !Enum.IsDefined(typeof(Delivery), delivery) ||
                stations == null || stations.Count > 32 || !ValidVisits()) return false;
            int purchases = stations.Count + (delivery == Delivery.None ? 0 : 1);
            int upgrades = stations.FindAll(s => s.equipment != Equipment.Standard).Count;
            if (premiumVisits < 0 || premiumVisits > paidVisits ||
                (premiumVisits > 0 && !stations.Exists(s => s.equipment == Equipment.DirectDrive))) return false;
            long revenue = (long)paidVisits * Fee + (long)premiumVisits * (DirectFee - Fee);
            if (money < 0 || money != Budget + revenue - purchases * Price - upgrades * UpgradePrice) return false;
            for (int i = 0; i < stations.Count; i++)
            {
                var equipment = stations[i].equipment;
                if (!stations[i].InsideHall || !Enum.IsDefined(typeof(Equipment), equipment) ||
                    (equipment == Equipment.Pending && !IsBusy(i))) return false;
                for (int j = 0; j < i; j++)
                    if (stations[i].Overlaps(stations[j])) return false;
            }
            return true;
        }
    }
}
