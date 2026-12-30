using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    // ================================================================ content (game.json)

    /// <summary>Commercial and engineering facts of one vehicle module. Prices are for standard quality.</summary>
    [Serializable] public class ComponentDef { public string id, tip; public int cost; public float weight, work = 1, hp, rated, reliability, comfort, finish, room; }
    [Serializable] public class GradeDef { public string name, tip; public float cost = 1, reliability, finish, comfort, work = 1, faults = 1; }
    [Serializable] public class TestDef { public string name, tip; public int days, cost; public float reliability; }
    [Serializable] public class PaceDef { public string name, tip; public float speed = 1, faults = 1; }
    [Serializable] public class HallDef { public string name, tip, floor; public int width, depth, cost, rent; public PropSpot[] dressing = Array.Empty<PropSpot>(); }
    [Serializable] public class SegmentDef { public string id, name, tip, icon; public float buyers, growth, budget, sense, want, reliability, performance, comfort, finish, room; }
    [Serializable] public class RivalDef { public string id, name, motto, color, paint, paint2; public int cash, capacity, lean; public int[] grades; public string[] names, modules; }

    [Serializable]
    public class GameData
    {
        public int startYear, startMonth, cash, ticksPerDay; public float moveSpeed;
        public ComponentDef[] components; public GradeDef[] grades; public TestDef[] tests; public PaceDef[] paces; public HallDef[] halls;
        public SegmentDef[] segments; public RivalDef[] rivals; public string[] people;
    }

    // ================================================================ state (the save file)

    public enum ModelStatus { Developing, Ready, Retired }

    /// <summary>A released vehicle model of any manufacturer. The design is frozen once development starts.</summary>
    [Serializable]
    public class CarModel
    {
        public int id, maker;                       // maker 0 = player, otherwise rival number
        public string name; public VehicleDefinition design; public int[] grades = { 1, 1, 1 }; public int test;
        public ModelStatus status; public float devLeft;
        public int price; public bool build; public int stockLimit = 4, keepParts;
        public int launched = -1;                   // day of the first sale opportunity
        public int built, sold, missed, claims; public float record = 0.5f; // record: how dependable the public believes it is
        public double revenue, partsSold, labourSold, warranty;
        public int soldMonth, soldLast, missedMonth, missedLast, builtMonth, builtLast;
        public int recentClaims, campaignDay = -999; public bool scandal; public int milestone;
    }

    [Serializable] public class Worker { public int id, station; public string name; public float skill; public int wage; public bool founder; public int hired; }
    [Serializable] public class PartStock { public string key; public int count; public double value; }
    [Serializable] public class PartOrder { public string key; public int count, due; public double value; }
    [Serializable] public class StockCar { public int model, day, defects; public float cost, labour; }
    /// <summary>Something that will happen to a car already sold.</summary>
    [Serializable] public class FieldEvent { public int day, model; public bool claim, fault; public float score; }

    /// <summary>One month of accounts. Cash items and profit items are kept apart, so tied-up money stays visible.</summary>
    [Serializable]
    public class MonthBook
    {
        public int month;
        // cash movements (positive = in)
        public double cashSales, cashParts, cashWages, cashRent, cashWarranty, cashEquipment, cashPremises, cashDevelopment, cashInterest, cashLoan;
        // costs that only affect profit
        public double partsUsed, depreciation, losses;
        public double endCash, endParts, endWork, endCars, endFixed, endLoan, startEquity;
        public int built, sold; public bool closed;
        public double CashChange => cashSales + cashParts + cashWages + cashRent + cashWarranty + cashEquipment + cashPremises + cashDevelopment + cashInterest + cashLoan;
        /// <summary>Sales less the parts in the cars sold and the running costs. Buying equipment is not a cost; its wear is.</summary>
        public double Profit => cashSales - partsUsed + cashWages + cashRent + cashWarranty + cashDevelopment + cashInterest - depreciation - losses;
        public double Equity => endCash + endParts + endWork + endCars + endFixed - endLoan;
    }

    [Serializable]
    public class NewsItem
    {
        public int day; public string kind, headline, body, caption, extra = ""; public bool major, read;
        public VehicleDefinition car; public bool hasCar;
    }

    [Serializable]
    public class RivalState
    {
        public int def; public double cash; public float capacity, progress, reputation = 50, awareness = 0.6f; public bool closed; public int closedDay;
        public int nameIndex, lastLaunch, badMonths, planned; public double profitMonth, profitLast; public int soldMonth, soldLast; public string plan = "";
    }

    [Serializable]
    public class CompanyState
    {
        public int version = 1; public string company = "", founder = ""; public ulong rng = 1;
        public int day, tick; public double cash, loan, premises; public int hall, pace = 1;
        public float reputation = 45, awareness = 0.2f; public int overdraftDays; public bool bankrupt;
        public int nextId = 1, nextModel = 1; public float supplier = 1; // parts price level
        public List<Worker> workers = new List<Worker>(), applicants = new List<Worker>();
        public List<CarModel> models = new List<CarModel>();   // every manufacturer
        public List<VehicleDefinition> drafts = new List<VehicleDefinition>();
        public List<PartStock> parts = new List<PartStock>(); public List<PartOrder> orders = new List<PartOrder>();
        public List<StockCar> yard = new List<StockCar>(); public List<FieldEvent> field = new List<FieldEvent>();
        public List<MonthBook> books = new List<MonthBook>(); public List<NewsItem> news = new List<NewsItem>();
        public List<RivalState> rivals = new List<RivalState>(); public List<float> segmentQueue = new List<float>();
        public LineSave line; public int lastMajorNews = -99, totalSold, totalBuilt; public bool guideDone; public int guideHired, guideExpanded;
    }

    /// <summary>What a design is worth, on scales from 0 to 1. Shown to the player and used by buyers.</summary>
    public struct Ratings { public float Performance, Reliability, Comfort, Finish, Room, Weight, Power, Stress; public int Mph; public float Overall => (Reliability + Comfort + Finish + Room + Performance) / 5; }
}
