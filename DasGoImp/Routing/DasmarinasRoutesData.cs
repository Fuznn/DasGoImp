namespace DasGoImp.Routing;

public static class DasmarinasRoutesData
{
    public static IReadOnlyList<TransitRoute> GetAllRoutes()
    {
        var routes = new List<TransitRoute>();
        AddHighwayAndTrunkRoutes(routes);
        DasmarinasSecondaryRoutesData.AddDbbAndLoopRoutes(routes);
        return routes;
    }

    private static void AddHighwayAndTrunkRoutes(List<TransitRoute> routes)
    {
        // 1. Aguinaldo Main Trunk
        AddBidirectional(routes, "aguinaldo-trunk", "Aguinaldo Main Trunk",
            "Dasma / Pala-Pala / Silang", "Via Aguinaldo Highway", "#0B5D0E",
            TransitVehicleType.TraditionalJeepney, 3.0, 20.0,
            [
                "patio-tanza", "salitran", "southplains", "ancona", "agustina-cristina",
                "guevarra-st", "camerino-ave", "dasma-central", "central-market",
                "vista-mall", "tierra-ana", "san-agustin", "vineyard", "pala-pala",
                "robinsons", "pcu", "uts-blvd", "bucal", "new-era", "washington", "malinta"
            ],
            "Aguinaldo Main Trunk (Southbound)", "Aguinaldo Main Trunk (Northbound)",
            "Pala-Pala / Silang", "Imus / Bacoor");

        // 2. SM-Bayan
        AddBidirectional(routes, "sm-bayan", "Jeep (SM-Bayan)",
            "SM Dasma / Bayan", "Via Vista Mall & Aguinaldo Hwy", "#7EE000",
            TransitVehicleType.TraditionalJeepney, 4.0, 17.5,
            [
                "dasma-bayan", "malihan", "villa-catalina", "vista-mall",
                "tierra-ana", "san-agustin", "vineyard", "pala-pala", "sm-city"
            ],
            "Jeep (SM-Bayan -> SM City)", "Jeep (SM-Bayan -> Bayan)",
            "SM Pala-Pala / SM City", "Dasma Bayan");

        // 12. Bayan - Imus BDO
        AddBidirectional(routes, "bayan-imus", "Jeep (Bayan-Imus)",
            "Dasma Bayan / Sabang / Imus", "Via Sabang Rd", "#C43CC4",
            TransitVehicleType.TraditionalJeepney, 4.5, 18.0,
            ["dasma-bayan", "mangubat-guevarra", "san-jose", "sabang", "parklane", "lto", "dentonville"],
            "Jeep (Bayan -> Sabang / Imus)", "Jeep (Imus / Sabang -> Bayan)",
            "Sabang / Imus BDO", "Dasma Bayan");

        // 13. Silang - Dasma Bayan - Zapote
        AddBidirectional(routes, "silang-bayan-zapote", "Jeep (Silang Signage)",
            "Silang / Dasma Bayan / Zapote", "Via Aguinaldo Hwy & Bayan", "#4A4A4A",
            TransitVehicleType.TraditionalJeepney, 3.5, 18.5,
            [
                "malinta", "washington", "new-era", "bucal", "uts-blvd", "pcu",
                "robinsons", "pala-pala", "vineyard", "san-agustin", "tierra-ana",
                "vista-mall", "central-market", "dasma-central", "camerino-ave",
                "dasma-bayan", "mangubat-guevarra", "guevarra-st",
                "agustina-cristina", "ancona", "southplains", "salitran", "patio-tanza"
            ],
            "Jeep (Silang -> Bayan / Zapote)", "Jeep (Zapote -> Bayan / Silang)",
            "Dasma Bayan / Zapote", "Pala-Pala / Silang");

        // 14. Robinsons - Paliparan
        AddBidirectional(routes, "robinsons-paliparan", "Jeep (Robinsons-Paliparan)",
            "Robinsons / SM / Paliparan", "Via Governor's Drive", "#8D8D24",
            TransitVehicleType.TraditionalJeepney, 4.0, 19.5,
            [
                "robinsons", "pala-pala", "sm-city", "st-charbel", "manila-memorial",
                "piela", "island-park", "pacific-parkplace", "unitop",
                "molino-paliparan", "paliparan-2", "pook", "san-marino", "paliparan"
            ],
            "Jeep (Robinsons -> Paliparan)", "Jeep (Paliparan -> Robinsons)",
            "Paliparan / Governor's Drive", "SM Dasma / Robinsons");

        // 16. Aguinaldo - Trece / Indang
        AddBidirectional(routes, "aguinaldo-trece", "Jeep (Pala-Pala / Trece)",
            "Aguinaldo Hwy / Langkaan / FCIE", "Via Pala-Pala & Governor's Drive", "#DF2B20",
            TransitVehicleType.TraditionalJeepney, 4.0, 20.0,
            [
                "patio-tanza", "salitran", "southplains", "ancona", "agustina-cristina",
                "guevarra-st", "camerino-ave", "dasma-central", "central-market",
                "vista-mall", "tierra-ana", "san-agustin", "vineyard", "pala-pala",
                "metrogate", "tierra-vista", "langkaan", "villa-dona", "fcie"
            ],
            "Jeep (Pala-Pala -> Trece / FCIE)", "Jeep (Trece -> Pala-Pala / Imus)",
            "Langkaan / FCIE / Trece", "Pala-Pala / Aguinaldo");

        // 17. PITX - Dasma (Jeep)
        AddBidirectional(routes, "pitx-dasma", "Jeep (Pala-Pala Signage)",
            "Aguinaldo / Bayan / Pala-Pala", "Via Dasma Bayan & Vista Mall", "#B98EF0",
            TransitVehicleType.TraditionalJeepney, 4.5, 18.0,
            [
                "patio-tanza", "salitran", "southplains", "ancona", "agustina-cristina",
                "guevarra-st", "mangubat-guevarra", "dasma-bayan", "malihan",
                "villa-catalina", "vista-mall", "tierra-ana", "san-agustin",
                "vineyard", "pala-pala", "robinsons"
            ],
            "Jeep (Bayan -> Pala-Pala)", "Jeep (Pala-Pala -> Bayan / PITX)",
            "Pala-Pala / Robinsons", "Dasma Bayan / Aguinaldo");

        // 18. PITX - GMA (Modern Jeepney)
        AddBidirectional(routes, "pitx-gma", "Modern Jeep (PITX-GMA)",
            "Salawag / Paliparan / Technopark", "Via Molino-Paliparan Rd", "#EB6E62",
            TransitVehicleType.ModernJeepney, 6.0, 21.0,
            [
                "the-district-dasma", "sta-catalina", "salawag", "golden-city",
                "govermont", "armstrong", "sta-cecilia", "mabuhay-homes",
                "vista-ave", "paliparan", "san-marino", "pook", "paliparan-2",
                "molino-paliparan", "unitop", "technopark"
            ],
            "Modern Jeep (Salawag -> GMA)", "Modern Jeep (GMA -> Salawag / PITX)",
            "Paliparan / Technopark / GMA", "Salawag / Molino / PITX");

        // 21. Paliparan - Molino Trunk
        AddBidirectional(routes, "paliparan-molino", "Jeep (Paliparan-Molino)",
            "The District / Salawag / Paliparan", "Via Molino-Paliparan Rd", "#6A0DAD",
            TransitVehicleType.TraditionalJeepney, 3.5, 19.0,
            [
                "the-district-dasma", "sta-catalina", "salawag", "golden-city",
                "govermont", "armstrong", "sta-cecilia", "mabuhay-homes",
                "vista-ave", "paliparan"
            ],
            "Jeep (Salawag -> Paliparan)", "Jeep (Paliparan -> Salawag / Molino)",
            "Paliparan", "Salawag / Molino");

        // 22. Dasma - Alabang (Governor's Drive Bus)
        AddBidirectional(routes, "dasma-alabang", "Bus (Dasma-Alabang)",
            "Pala-Pala / SM City / Technopark", "Via Governor's Drive", "#1A1A1A",
            TransitVehicleType.CityBus, 7.0, 22.0,
            [
                "robinsons", "pala-pala", "sm-city", "st-charbel", "manila-memorial",
                "piela", "island-park", "pacific-parkplace", "unitop", "technopark"
            ],
            "Bus (Pala-Pala -> Alabang)", "Bus (Alabang -> SM Dasma)",
            "Technopark / GMA / Alabang", "SM City / Pala-Pala");

        // 23. Imus - GMA (Governor's Drive East-West)
        AddBidirectional(routes, "imus-gma", "Jeep (Imus-GMA)",
            "FCIE / Pala-Pala / Unitop / Technopark", "Via Governor's Drive", "#1971B8",
            TransitVehicleType.TraditionalJeepney, 5.0, 20.0,
            [
                "fcie", "villa-dona", "langkaan", "tierra-vista", "metrogate",
                "pala-pala", "sm-city", "st-charbel", "manila-memorial",
                "piela", "island-park", "pacific-parkplace", "unitop", "technopark"
            ],
            "Jeep (FCIE -> SM / GMA)", "Jeep (GMA -> SM / FCIE)",
            "SM City / Unitop / GMA", "Pala-Pala / Langkaan / FCIE");

        // 24. 401 Talon - Dasma via Sabang
        AddBidirectional(routes, "route-401", "Modern Jeep (401 Sabang-Bayan)",
            "Sabang / Dasma Bayan / Salitran", "Via Sabang & Aguinaldo Hwy", "#D4B000",
            TransitVehicleType.ModernJeepney, 6.0, 18.0,
            [
                "dentonville", "lto", "parklane", "sabang", "san-jose",
                "mangubat-guevarra", "dasma-bayan", "malihan", "dasma-central",
                "camerino-ave", "guevarra-st", "agustina-cristina", "ancona",
                "southplains", "salitran", "patio-tanza"
            ],
            "Modern Jeep (401 -> Bayan / Salitran)", "Modern Jeep (401 -> Bayan / Sabang)",
            "Dasma Bayan / Salitran", "Sabang / Imus");
    }

    internal static void AddBidirectional(
        List<TransitRoute> target,
        string key,
        string signage,
        string corridorSummary,
        string viaDescription,
        string colorHex,
        TransitVehicleType vehicleType,
        double waitMinutes,
        double speedKmh,
        string[] forwardStops,
        string forwardName,
        string reverseName,
        string forwardSignage,
        string reverseSignage)
    {
        target.Add(new TransitRoute(
            $"{key}-fwd", key, forwardName, $"{signage} ({forwardSignage})",
            $"{corridorSummary} • {viaDescription}", colorHex, vehicleType,
            waitMinutes, speedKmh, forwardStops));

        var reverseStops = new string[forwardStops.Length];
        for (var i = 0; i < forwardStops.Length; i++)
            reverseStops[i] = forwardStops[forwardStops.Length - 1 - i];

        target.Add(new TransitRoute(
            $"{key}-rev", key, reverseName, $"{signage} ({reverseSignage})",
            $"{corridorSummary} • {viaDescription}", colorHex, vehicleType,
            waitMinutes, speedKmh, reverseStops));
    }
}
