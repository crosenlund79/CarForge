using System;
using System.Collections.Generic;

namespace CarForge.Core
{
    // ================================================================ content (game.json)

    /// <summary>Commercial and engineering facts of one vehicle module. Prices are for standard quality.</summary>
    [Serializable] public class ComponentDef { public string id, tip; public int cost; public float weight, work = 1, hp, rated, reliability, comfort, finish, room, cargo, performance, gear = 1, thrift = 1; public string fit = "", name = ""; }
    [Serializable] public class GradeDef { public string name, tip; public float cost = 1, reliability, finish, comfort, work = 1, faults = 1; }
    [Serializable] public class TestDef { public string name, tip; public int days, cost; public float reliability; }
    [Serializable] public class PaceDef { public string name, tip; public float speed = 1, faults = 1; }
    [Serializable] public class HallDef { public string name, tip, floor; public int width, depth, cost, rent; public PropSpot[] dressing = Array.Empty<PropSpot>(); }
    [Serializable] public class SegmentDef { public string id, name, tip, icon; public float buyers, growth, budget, sense, want, reliability, performance, comfort, finish, room, economy, cargo; }
    [Serializable] public class RivalDef { public string id, name, motto, color, paint, paint2; public int cash, capacity, lean; public int[] grades; public string[] names, modules, techs = Array.Empty<string>(), territories = Array.Empty<string>(), secondModules = Array.Empty<string>(); public string home, secondPaint = "black", bent = "", character = ""; }

    /// <summary>A sales region round a city. Buyers, budgets and taste are relative to the ordinary buyer groups.</summary>
    [Serializable]
    public class CityDef
    {
        public string id, name, country, region, tip, market, industry, facts; public bool start; public float lat, lon;
        public float[] buyers, budgets; public float growth = 1, reliability, performance, comfort, finish, room; // additions to every group's priorities
        public float wages = 1, parts = 1, rent = 1, skill, duty, agency = 1; public int delivery = 2, applicants = 4; // duty applies to cars from other countries
    }

    /// <summary>Something the drawing office can find out. Unlocks parts, or improves how the company works.</summary>
    [Serializable]
    public class TechDef
    {
        public string id, name, tip, field, benefit; public int year, cost, days; public string[] needs = Array.Empty<string>(), parts = Array.Empty<string>(), ops = Array.Empty<string>(), stations = Array.Empty<string>();
        public float faults = 1, speed = 1, setup = 1, conveyor = 1; public bool later, paints; // later: belongs to an era the game does not reach yet; paints: brings colours
    }
    [Serializable] public class OutletLevel { public string name, tip; public int cost, upkeep, capacity; }

    [Serializable] public class OfficeDef { public string name, tip; public int cost, desks, width, depth; }
    [Serializable] public class DeptDef { public string id, name, role, icon, tip; public int wage; }

    /// <summary>How the world changes over the years. Every list has one value for each entry of 'years'; between them it moves in a straight line.
    /// 'others' is the pull of the many small makes and of not buying at all, 'development' the cost of drawings, trials and dies.</summary>
    [Serializable] public class EraDef { public int[] years; public float[] prices, wages, others, development; public CurveDef[] buyers, budgets; public StandardDef standards; }
    [Serializable] public class CurveDef { public float[] v; }
    [Serializable] public class StandardDef { public float[] performance, reliability, comfort, finish, room, economy, cargo; }
    /// <summary>A representative event of the time. It changes conditions in some countries for a while and decides nothing for anybody.</summary>
    [Serializable] public class EventDef { public string id, name, headline, body, kind, tip; public int year, month, months; public string[] countries = Array.Empty<string>(); public float[] buyers; public float budget = 1, parts = 1, wages = 1, duty = -1; }

    /// <summary>A customer who orders many cars at once, and what the cars must be able to do, judged like buyers judge them.</summary>
    [Serializable] public class ContractDef { public string id, name, icon, text, segment; public int from = 1908, to = 2100, most = 60; public float price = 1, size = 1, reliability, cargo, room, comfort, finish, performance, economy; }

    [Serializable]
    public class GameData
    {
        public int startYear, startMonth, cash, ticksPerDay; public float moveSpeed;
        public ComponentDef[] components; public GradeDef[] grades; public TestDef[] tests; public PaceDef[] paces; public HallDef[] halls;
        public SegmentDef[] segments; public RivalDef[] rivals; public string[] people; public CityDef[] cities; public TechDef[] techs; public OutletLevel[] outlets; public int[] advertising;
        public ContractDef[] contracts = Array.Empty<ContractDef>(); public EraDef era; public EventDef[] events; public OfficeDef[] offices; public DeptDef[] departments;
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
        public int recentClaims, campaignDay = -999; public bool scandal; public int milestone, planned;
        public int parent, generation = 1, firstBuilt = -1, lastBuilt = -1, ended = -1, studied = -999; public bool held; public List<Flaw> flaws = new List<Flaw>(); public List<MonthCount> log = new List<MonthCount>(); // log: cars built by month
        [NonSerialized] public bool Rated; [NonSerialized] public Ratings Raw; // a released design never changes, so its rating is kept
    }

    [Serializable] public class Worker { public int id, station; public string name, role = ""; public float skill; public int wage; public bool founder, engineer; public int hired; }
    [Serializable] public class PartStock { public string key; public int count; public double value; }
    [Serializable] public class PartOrder { public string key; public int count, due; public double value; }
    [Serializable] public class StockCar { public int model, day, defects; public float cost, labour; public bool inspected; public List<int> faults = new List<int>(); }
    /// <summary>Something that will happen to a car already sold.</summary>
    [Serializable] public class FieldEvent { public int day, model, cause, area, station, flaw, made; public bool claim, fault; public float score; }
    [Serializable] public class MonthCount { public int month, count; }

    /// <summary>A hidden weakness of one part of a design. Cars built from the day 'cured' on are free of it.</summary>
    [Serializable] public class Flaw { public int slot, cured = -1, recall = -1, claims, cars; public float chance; public bool known; }
    /// <summary>Repairs of one kind, counted by the month in which the cars were built. 'studied' of them have been investigated.</summary>
    [Serializable] public class FaultTally { public int model, month, area, cause, station, flaw, count, studied; }
    [Serializable] public class Inquiry { public int model; public float left; }
    [Serializable] public class Incident { public int day, model, area, flaw, harm; public bool warned; public string city = "", part = ""; public double cost; }
    [Serializable] public class CareState { public int station, until; }

    public enum EngineStatus { Developing, Ready, Retired }
    /// <summary>One version of an engine the company developed itself. 'shape' is the kind of engine in the catalogue it is built like.</summary>
    [Serializable]
    public class OwnEngine
    {
        public int id, parent, version = 1, tune = 1, make = 1, test = 1, since, keep, source, made, madeMonth, madeLast, cost; public string name = "", shape = ""; public EngineStatus status; public float size = 1, devLeft, devTotal, hp, litres, weight, thrift = 1, reliability, work = 1, comfort, finish;
        public List<int> bad = new List<int>(); // stages that left a fault in engines now in the stores
        public string Title => version > 1 ? $"{name} Mk {version}" : name;
    }
    [Serializable] public class EngineStage { public int level = 1; public float value, install; }
    [Serializable] public class EngineUnit { public int engine, stage, fault; public float progress, cost; public bool done; }
    /// <summary>state: 0 offered, 1 signed, 2 fulfilled, 3 failed, 4 gone.</summary>
    [Serializable] public class Contract { public int id, state, quantity, delivered, price, offered, expires, days, due, model; public string kind = "", city = ""; public double penalty; public bool first; }

    /// <summary>One month of accounts. Cash items and profit items are kept apart, so tied-up money stays visible.</summary>
    [Serializable]
    public class MonthBook
    {
        public int month;
        // cash movements (positive = in)
        public double cashSales, cashParts, cashWages, cashRent, cashWarranty, cashEquipment, cashPremises, cashDevelopment, cashInterest, cashLoan, cashResearch, cashRetooling, cashSelling, cashFreight, cashUpkeep;
        // costs that only affect profit
        public double partsUsed, depreciation, losses;
        public double endCash, endParts, endWork, endCars, endFixed, endLoan, startEquity;
        public int built, sold; public bool closed;
        public double CashChange => cashSales + cashParts + cashWages + cashRent + cashWarranty + cashEquipment + cashPremises + cashDevelopment + cashInterest + cashLoan + cashResearch + cashRetooling + cashSelling + cashFreight + cashUpkeep;
        /// <summary>Sales less the parts in the cars sold and the running costs. Buying equipment is not a cost; its wear is.</summary>
        public double Profit => cashSales - partsUsed + cashWages + cashRent + cashWarranty + cashDevelopment + cashInterest + cashResearch + cashRetooling + cashSelling + cashFreight + cashUpkeep - depreciation - losses;
        public double Equity => endCash + endParts + endWork + endCars + endFixed - endLoan;
    }

    [Serializable]
    public class NewsItem
    {
        public int day; public string kind, headline, body, caption, extra = ""; public bool major, read;
        public VehicleDefinition car; public bool hasCar;
    }

    /// <summary>What the public of one region knows, and the buyers waiting to choose.</summary>
    [Serializable] public class MarketState { public string city = ""; public float[] aware = Array.Empty<float>(), queue = Array.Empty<float>(); }

    /// <summary>A maker's sales office in a region. The home office sells from the works gate and has no limit.</summary>
    [Serializable] public class Outlet { public int maker, level, opens, closedMonths, marketing, soldMonth, soldLast, sold, missedMonth, missedLast; public string city = ""; public bool home; public double revenueMonth, revenueLast, costMonth, costLast; }

    [Serializable] public class TechProgress { public string id = ""; public float days; }

    /// <summary>An internal message. Ongoing problems keep one memo that is closed when the problem ends.</summary>
    [Serializable] public class Memo { public int id, day, solved = -1, line, station; public string kind = "", key = "", from = "", subject = "", body = "", page = ""; public bool read, urgent, typed, ongoing; }
    [Serializable] public class Watch { public string key = ""; public int since, seen; }

    [Serializable]
    public class RivalState
    {
        public int def; public double cash; public float capacity, progress, reputation = 50, awareness = 0.6f; public bool closed; public int closedDay;
        public int nameIndex, lastLaunch, lastMove, badMonths, planned; public List<string> techs = new List<string>(); public double profitMonth, profitLast; public int soldMonth, soldLast, war; public string plan = "";
    }

    [Serializable]
    public class CompanyState
    {
        public int version = 1; public string home = "", company = "", founder = ""; public ulong rng = 1;
        public int day, tick; public double cash, loan, premises; public int hall, office, pace = 1;
        public float reputation = 45, awareness = 0.2f; public int overdraftDays; public bool bankrupt;
        public int nextId = 1, nextModel = 1; public float supplier = 1; // parts price level
        public List<Worker> workers = new List<Worker>(), applicants = new List<Worker>();
        public List<CarModel> models = new List<CarModel>();   // every manufacturer
        public List<VehicleDefinition> drafts = new List<VehicleDefinition>();
        public List<PartStock> parts = new List<PartStock>(); public List<PartOrder> orders = new List<PartOrder>();
        public List<StockCar> yard = new List<StockCar>(); public List<FieldEvent> field = new List<FieldEvent>();
        public List<MonthBook> books = new List<MonthBook>(); public List<NewsItem> news = new List<NewsItem>();
        public List<RivalState> rivals = new List<RivalState>(); public List<float> segmentQueue = new List<float>();
        public List<MarketState> markets = new List<MarketState>(); public List<Outlet> outlets = new List<Outlet>();
        public List<string> techs = new List<string>(); public List<TechProgress> progress = new List<TechProgress>(); public string project = ""; public bool founderResearch; public List<Worker> engineers = new List<Worker>(); // engineers looking for a post
        public List<Memo> memos = new List<Memo>(); public List<Watch> watches = new List<Watch>(); public int guideSeen;
        public LineSave line; public int lastMajorNews = -99, totalSold, totalBuilt; public bool guideDone; public int guideHired, guideExpanded;
        public List<OwnEngine> engines = new List<OwnEngine>(); public List<EngineStage> shop = new List<EngineStage>(); public List<EngineUnit> shopUnits = new List<EngineUnit>(); public List<FaultTally> faults = new List<FaultTally>(); public List<Inquiry> inquiries = new List<Inquiry>();
        public List<Incident> incidents = new List<Incident>(); public List<CareState> care = new List<CareState>(); public List<Contract> contracts = new List<Contract>(); public int leader = -1, leadNext = -1, leadMonths;
    }

    /// <summary>What a design is worth. As engineering values these grow over the decades; judged by the buyers of a year they run from 0 to 1.</summary>
    public struct Ratings { public float Performance, Reliability, Comfort, Finish, Room, Economy, Cargo, Weight, Power, Stress; public int Mph; public float Overall => (Reliability + Comfort + Finish + Room + Performance) / 5; }
}
