namespace DasGoImp.Routing;

internal static class DasmarinasSecondaryRoutesData
{
    public static void AddDbbAndLoopRoutes(List<TransitRoute> routes)
    {
        // 3. SM-DBB-C
        DasmarinasRoutesData.AddBidirectional(routes, "sm-dbb-c", "Jeep (SM-DBB-C)",
            "SM City / DLSU-D / Area C", "Via Pala-Pala & Mangubat Blvd", "#F28C28",
            TransitVehicleType.TraditionalJeepney, 4.5, 17.0,
            [
                "sm-city", "pala-pala", "vineyard", "san-agustin",
                "tierra-ana", "vista-mall", "central-market", "dasma-central",
                "dlsumc", "eac", "villa-isabel", "burol-main", "promenade",
                "dlsu-d", "windward-hills", "pagamutan", "sta-fe",
                "fatima", "s-francisco-s-mateo", "torres-ave", "sta-cristina-dbb-c"
            ],
            "Jeep (SM-DBB-C -> Area C)", "Jeep (SM-DBB-C -> SM City)",
            "DBB-C / DLSU-D / Area C", "SM City / Pala-Pala");

        // 4. Bayan Loop (DBB-C)
        DasmarinasRoutesData.AddBidirectional(routes, "bayan-loop-c", "Jeep (Bayan Loop DBB-C)",
            "Dasma Bayan / Area C", "Via WalterMart & DLSU-D", "#1E8F7B",
            TransitVehicleType.TraditionalJeepney, 4.5, 16.5,
            [
                "dasma-bayan", "mangubat-guevarra", "guevarra-st", "camerino-ave",
                "dasma-central", "dlsumc", "eac", "villa-isabel", "burol-main",
                "promenade", "dlsu-d", "windward-hills", "pagamutan",
                "sta-fe", "fatima", "s-francisco-s-mateo", "torres-ave", "sta-cristina-dbb-c"
            ],
            "Jeep (Bayan Loop -> DBB-C)", "Jeep (Bayan Loop DBB-C -> Bayan)",
            "Area C / DBB-C", "Dasma Bayan");

        // 5. Bayan Loop (DBB-D)
        DasmarinasRoutesData.AddBidirectional(routes, "bayan-loop-d", "Jeep (Bayan Loop DBB-D)",
            "Dasma Bayan / Area D", "Via Burol Main & Emmanuel Bergado", "#F49AC1",
            TransitVehicleType.TraditionalJeepney, 5.0, 16.0,
            [
                "mangubat-guevarra", "dasma-bayan", "malihan", "dasma-central",
                "dlsumc", "eac", "villa-isabel", "burol-main", "summerwind",
                "sta-maria", "san-antonio-dp", "emmanuel-bergado", "san-luis",
                "luaviminda", "helping-dbb-d"
            ],
            "Jeep (Bayan Loop -> DBB-D)", "Jeep (Bayan Loop DBB-D -> Bayan)",
            "Area D / Helping / Burol", "Dasma Bayan");

        // 6. Bayan Loop (Paliparan)
        DasmarinasRoutesData.AddBidirectional(routes, "bayan-loop-paliparan", "Jeep (Bayan Loop Paliparan)",
            "Dasma Bayan / Paliparan", "Via Burol, Area D & Victoria Reyes", "#BA702A",
            TransitVehicleType.TraditionalJeepney, 5.5, 16.5,
            [
                "mangubat-guevarra", "dasma-bayan", "malihan", "dasma-central",
                "dlsumc", "eac", "villa-isabel", "burol-main", "summerwind",
                "sta-maria", "san-antonio-dp", "emmanuel-bergado", "san-luis",
                "luaviminda", "helping-dbb-d", "bautista", "victoria-reyes", "paliparan"
            ],
            "Jeep (Bayan Loop -> Paliparan)", "Jeep (Bayan Loop Paliparan -> Bayan)",
            "Paliparan / Area D", "Dasma Bayan");

        // 7. Salitran - Salawag
        DasmarinasRoutesData.AddBidirectional(routes, "salitran-salawag", "Jeep (Salitran-Salawag)",
            "Salitran / Salawag", "Via Congressional Ave.", "#2CA6E0",
            TransitVehicleType.TraditionalJeepney, 5.0, 18.0,
            [
                "salitran", "crispulo-aguinaldo", "congressional-ave", "montclair",
                "garden-grove", "carlos-trinidad", "orchard", "fairway-view",
                "pasong-tinto", "salawag"
            ],
            "Jeep (Salitran -> Salawag)", "Jeep (Salawag -> Salitran)",
            "Salawag / Congressional", "Salitran / Aguinaldo");

        // 8. Intra-DBB (1-C)
        DasmarinasRoutesData.AddBidirectional(routes, "intra-dbb-1c", "Jeep (Intra-DBB 1-C)",
            "DBB-1 / Area C", "Via Kadiwa & Fatima", "#1A2B7C",
            TransitVehicleType.TraditionalJeepney, 4.0, 15.5,
            [
                "dbb-1", "arena", "h-2", "kadiwa", "dlsu-d", "windward-hills", "pagamutan",
                "sta-fe", "fatima", "s-francisco-s-mateo", "torres-ave", "sta-cristina-dbb-c"
            ],
            "Jeep (Intra-DBB 1 -> C)", "Jeep (Intra-DBB C -> 1)",
            "Area C / Kadiwa", "Area 1 / DBB-1");

        // 9. Intra-DBB (1-D)
        DasmarinasRoutesData.AddBidirectional(routes, "intra-dbb-1d", "Jeep (Intra-DBB 1-D)",
            "DBB-1 / Area D", "Via Kadiwa & Fatima", "#2AB057",
            TransitVehicleType.TraditionalJeepney, 4.0, 15.5,
            [
                "dbb-1", "arena", "h-2", "kadiwa", "dlsu-d", "windward-hills", "pagamutan",
                "sta-fe", "fatima", "luaviminda", "helping-dbb-d"
            ],
            "Jeep (Intra-DBB 1 -> D)", "Jeep (Intra-DBB D -> 1)",
            "Area D / Helping", "Area 1 / DBB-1");

        // 10. Intra-DBB (G-D)
        DasmarinasRoutesData.AddBidirectional(routes, "intra-dbb-gd", "Jeep (Intra-DBB G-D)",
            "DBB-G / Area D", "Via St. Peter, Kadiwa & Fatima", "#A8185B",
            TransitVehicleType.TraditionalJeepney, 4.5, 15.5,
            [
                "dbb-g", "st-peter", "san-miguel", "arena", "h-2", "kadiwa", "dlsu-d",
                "windward-hills", "pagamutan", "sta-fe", "fatima", "luaviminda", "helping-dbb-d"
            ],
            "Jeep (Intra-DBB G -> D)", "Jeep (Intra-DBB D -> G)",
            "Area D / Helping", "Area G / St. Peter");

        // 11. Intra-DBB (G-C)
        DasmarinasRoutesData.AddBidirectional(routes, "intra-dbb-gc", "Jeep (Intra-DBB G-C)",
            "DBB-G / Area C", "Via St. Peter, Kadiwa & Fatima", "#1D35B3",
            TransitVehicleType.TraditionalJeepney, 4.5, 15.5,
            [
                "dbb-g", "st-peter", "san-miguel", "arena", "h-2", "kadiwa", "dlsu-d",
                "windward-hills", "pagamutan", "sta-fe", "fatima",
                "s-francisco-s-mateo", "torres-ave", "sta-cristina-dbb-c"
            ],
            "Jeep (Intra-DBB G -> C)", "Jeep (Intra-DBB C -> G)",
            "Area C / Kadiwa", "Area G / St. Peter");

        // 15a. Walter - DBB-1
        DasmarinasRoutesData.AddBidirectional(routes, "walter-dbb-1", "Jeep (Walter-DBB-1)",
            "WalterMart / Salitran / DBB-1", "Via Congressional & St. Peter", "#5227B5",
            TransitVehicleType.TraditionalJeepney, 4.5, 17.0,
            [
                "dasma-central", "camerino-ave", "guevarra-st", "agustina-cristina",
                "ancona", "southplains", "salitran", "crispulo-aguinaldo",
                "congressional-ave", "cardinal", "south-garden", "st-peter",
                "san-miguel", "arena", "dbb-1"
            ],
            "Jeep (Walter -> DBB-1)", "Jeep (DBB-1 -> Walter)",
            "DBB-1 / Salitran", "WalterMart / Dasma Central");

        // 15b. Walter - DBB-G
        DasmarinasRoutesData.AddBidirectional(routes, "walter-dbb-g", "Jeep (Walter-DBB-G)",
            "WalterMart / Salitran / DBB-G", "Via Congressional & St. Peter", "#5227B5",
            TransitVehicleType.TraditionalJeepney, 5.5, 17.0,
            [
                "dasma-central", "camerino-ave", "guevarra-st", "agustina-cristina",
                "ancona", "southplains", "salitran", "crispulo-aguinaldo",
                "congressional-ave", "cardinal", "south-garden", "st-peter", "dbb-g"
            ],
            "Jeep (Walter -> DBB-G)", "Jeep (DBB-G -> Walter)",
            "DBB-G / St. Peter", "WalterMart / Dasma Central");

        // 19. PITX - DBB-1 (Modern Jeepney)
        DasmarinasRoutesData.AddBidirectional(routes, "pitx-dbb-1", "Modern Jeep (PITX-DBB-1)",
            "Salitran / Congressional / DBB-1", "Via Congressional & St. Peter", "#5E8F25",
            TransitVehicleType.ModernJeepney, 6.0, 19.0,
            [
                "patio-tanza", "salitran", "crispulo-aguinaldo", "congressional-ave",
                "cardinal", "south-garden", "st-peter", "san-miguel", "arena", "dbb-1"
            ],
            "Modern Jeep (Salitran -> DBB-1)", "Modern Jeep (DBB-1 -> PITX)",
            "DBB-1 / Area 1", "Salitran / PITX");

        // 20. MM - DBB-C
        DasmarinasRoutesData.AddBidirectional(routes, "mm-dbb-c", "Jeep (MM-DBB-C)",
            "WalterMart / DLSU-D / Area C", "Via Mangubat Blvd & Kadiwa", "#2EC82E",
            TransitVehicleType.TraditionalJeepney, 4.0, 17.0,
            [
                "dasma-central", "dlsumc", "eac", "villa-isabel", "burol-main",
                "promenade", "dlsu-d", "windward-hills", "pagamutan",
                "sta-fe", "fatima", "s-francisco-s-mateo", "torres-ave", "sta-cristina-dbb-c"
            ],
            "Jeep (Walter -> DLSU-D / DBB-C)", "Jeep (DBB-C -> DLSU-D / Walter)",
            "DLSU-D / Area C", "DLSUMC / WalterMart");
    }
}

