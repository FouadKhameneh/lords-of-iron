using System.Collections.Generic;

namespace MiddleEarth.Settlements {
    public enum BuildingStyle { Hobbit, Timber, Stone, Elven, Dwarven, Mordor, Ruin, Harbour }
    public enum PlaceSize { Hamlet, Village, Town, City, Fort }

    public readonly struct Place {
        public readonly string Name, Region, Allegiance;
        public readonly double East, North;
        public readonly BuildingStyle Style;
        public readonly PlaceSize Size;

        public Place(string name,string region,double east,double north,BuildingStyle style,PlaceSize size,string allegiance){
            Name=name;Region=region;East=east;North=north;Style=style;Size=size;Allegiance=allegiance;
        }
    }

    public static class Places {
        static Place Shire(string name,double east,double north,PlaceSize size=PlaceSize.Village){
            return new Place(name,"The Shire",east,north,BuildingStyle.Hobbit,size,"FreePeoples");
        }

        public static IReadOnlyList<Place> LateThirdAge { get; } = new[]{
            Shire("Bywater",268.4,474.9),Shire("Overhill",263.9,481.8),
            Shire("Waymeet",248.1,468.6),Shire("Michel Delving",231.7,463.4,PlaceSize.Town),
            Shire("Little Delving",231.4,470.4),Shire("Undertowers",209.6,468.0),
            Shire("Greenholm",217.8,465.1),Shire("Delving",225.8,461.3),
            Shire("Needlehole",239.8,487.8),Shire("Nobottle",223.1,486.7),
            Shire("Gamwich",239.0,476.5),Shire("Tighfield",235.8,481.1),
            Shire("Long Cleeve",234.6,491.8),Shire("Hardbottle",228.2,493.5),
            Shire("Longbottom",255.0,442.5),Shire("Whitwell",257.2,453.7),
            Shire("Willowbottom",273.2,444.3),Shire("Pincup",266.0,453.0),
            Shire("Tookbank",251.9,462.4),Shire("Tuckborough",258.4,465.3,PlaceSize.Town),
            Shire("Great Smials",259.1,465.9,PlaceSize.Hamlet),
            Shire("Underhill",265.9,477.6,PlaceSize.Hamlet),
            Shire("Woodhall",283.2,468.2),Shire("Stock",291.6,473.0),
            Shire("Rushey",292.2,459.1),Shire("Deephallow",295.0,453.0),
            Shire("Whitfurrows",277.7,478.4),Shire("Frogmorton",281.5,481.4),
            Shire("Budgeford",287.5,485.5),Shire("Dwaling",292.8,489.1),
            Shire("Scary",284.1,491.0),Shire("Quarry",280.1,493.6),
            Shire("Oatbarton",272.5,496.6),Shire("Mugworth",274.2,503.0),
            Shire("Bucklebury",301.6,469.9,PlaceSize.Town),Shire("Crickhollow",304.0,473.1,PlaceSize.Hamlet),
            Shire("Newbury",302.7,475.7),Shire("Standelf",304.1,465.8),
            Shire("Haysend",303.0,458.8),Shire("Breredon",305.9,467.3),
            new Place("Staddle","Bree-land",334.8,479.4,BuildingStyle.Timber,PlaceSize.Village,"FreePeoples"),
            new Place("Combe","Bree-land",339.9,483.2,BuildingStyle.Timber,PlaceSize.Village,"FreePeoples"),
            new Place("Archet","Bree-land",343.0,488.8,BuildingStyle.Timber,PlaceSize.Village,"FreePeoples"),
            new Place("Annúminas","Evendim",287,571,BuildingStyle.Ruin,PlaceSize.City,"Wild"),
            new Place("Amon Sûl","Eriador",394,486,BuildingStyle.Ruin,PlaceSize.Fort,"Wild"),
            new Place("Ost-in-Edhil","Eregion",486,429,BuildingStyle.Ruin,PlaceSize.Town,"Wild"),
            new Place("Carn Dûm","Angmar",457,681,BuildingStyle.Ruin,PlaceSize.Fort,"Wild"),
            new Place("Goblin-town","High Pass",520,566,BuildingStyle.Mordor,PlaceSize.Fort,"Mordor"),
            new Place("Framsburg","Anduin Vales",593,627,BuildingStyle.Ruin,PlaceSize.Town,"Wild"),
            new Place("Belegost","Blue Mountains",190,593,BuildingStyle.Dwarven,PlaceSize.City,"Wild"),
            new Place("Nogrod","Blue Mountains",205,553,BuildingStyle.Dwarven,PlaceSize.City,"Wild"),
            new Place("Forlond","Lindon",150,518,BuildingStyle.Elven,PlaceSize.Town,"FreePeoples"),
            new Place("Harlond of Lindon","Lindon",180,452,BuildingStyle.Elven,PlaceSize.Town,"FreePeoples"),
            new Place("Lake-town","Long Lake",886,555,BuildingStyle.Harbour,PlaceSize.Town,"FreePeoples"),
            new Place("Dáin's Hall","Iron Hills",1047,614,BuildingStyle.Dwarven,PlaceSize.Fort,"FreePeoples"),
            new Place("Aldburg","Eastfold",605,235,BuildingStyle.Timber,PlaceSize.Town,"Rohan"),
            new Place("Underharrow","Harrowdale",581,220,BuildingStyle.Timber,PlaceSize.Village,"Rohan"),
            new Place("Upbourn","Harrowdale",582,224,BuildingStyle.Timber,PlaceSize.Village,"Rohan"),
            new Place("Grimslade","Westfold",538,246,BuildingStyle.Timber,PlaceSize.Village,"Rohan"),
            new Place("Dunharrow","White Mountains",585,212,BuildingStyle.Stone,PlaceSize.Fort,"Rohan"),
            new Place("Harlond of Gondor","Pelennor",745,149,BuildingStyle.Harbour,PlaceSize.Town,"Gondor"),
            new Place("Calembel","Lamedon",633,132,BuildingStyle.Stone,PlaceSize.Town,"Gondor"),
            new Place("Linhir","Lebennin",647,105,BuildingStyle.Harbour,PlaceSize.Town,"Gondor"),
            new Place("Edhellond","Belfalas",608,104,BuildingStyle.Harbour,PlaceSize.Town,"Gondor"),
            new Place("Ethring","Ringló Vale",666,141,BuildingStyle.Stone,PlaceSize.Village,"Gondor"),
            new Place("Tarnost","Belfalas",623,111,BuildingStyle.Stone,PlaceSize.Town,"Gondor"),
            new Place("Cair Andros","Anduin",748,216,BuildingStyle.Stone,PlaceSize.Fort,"Gondor"),
            new Place("Emyn Arnen","Ithilien",794,142,BuildingStyle.Stone,PlaceSize.Village,"Gondor"),
            new Place("Henneth Annûn","Ithilien",797,214,BuildingStyle.Stone,PlaceSize.Fort,"Gondor"),
            new Place("Cirith Ungol","Mountains of Shadow",832,170,BuildingStyle.Mordor,PlaceSize.Fort,"Mordor"),
            new Place("Durthang","Udûn",873,262,BuildingStyle.Mordor,PlaceSize.Fort,"Mordor"),
            new Place("Umbar","Havens of Umbar",841,29,BuildingStyle.Harbour,PlaceSize.City,"Wild")
        };
    }
}
