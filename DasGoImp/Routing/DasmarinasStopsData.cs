namespace DasGoImp.Routing;

public static class DasmarinasStopsData
{
    public static IReadOnlyList<TransitStop> GetAllStops() =>
    [
        // Aguinaldo Highway Corridor (North -> South inside DC, snapped to highway centerline)
        Stop("patio-tanza", "Patio Tanza", "Salitran", 14.359402, 120.938167),
        Stop("salitran", "Salitran", "Salitran", 14.350430, 120.937680, "Salitran Crossing"),
        Stop("southplains", "Southplains", "Salitran", 14.346699, 120.937455),
        Stop("ancona", "Ancona", "Salitran", 14.342233, 120.937241),
        Stop("agustina-cristina", "Agustina / Cristina", "Salitran", 14.334956, 120.937953, "Agustina", "Cristina"),
        Stop("guevarra-st", "Guevarra St.", "Zone II", 14.333730, 120.938308),
        Stop("camerino-ave", "Camerino Ave.", "Zone IV", 14.329413, 120.939535),
        Stop("dasma-central", "Dasmariñas Central (WalterMart)", "Zone IV", 14.325401, 120.940903,
            "WalterMart Dasmarinas", "WalterMart", "Walter", "Dasma Central"),
        Stop("central-market", "Central Market", "Zone IV", 14.321900, 120.941693, "Dasma Market"),
        Stop("vista-mall", "Vista Mall Dasmariñas", "San Agustin II", 14.316675, 120.943891,
            "Vista Mall", "Vista Mall Dasmarinas"),
        Stop("tierra-ana", "Tierra Ana / Via Verde", "San Agustin II", 14.311175, 120.948945, "Tierra Ana", "Via Verde"),
        Stop("san-agustin", "San Agustin", "San Agustin", 14.308966, 120.951044),
        Stop("vineyard", "Vineyard", "San Agustin I", 14.306622, 120.952768),
        Stop("pala-pala", "Pala-Pala", "Sampaloc I", 14.302277, 120.953768, "Pala - Pala", "Pala-Pala Crossing"),
        Stop("robinsons", "Robinsons Place Dasmariñas", "Sampaloc I", 14.299340, 120.954794,
            "Robinsons", "Robinson Pala - Pala", "Robinsons Pala-Pala"),
        Stop("pcu", "PCU Dasmariñas", "Sampaloc I", 14.290357, 120.959045, "PCU"),
        Stop("uts-blvd", "UTS Blvd", "Sampaloc II", 14.286731, 120.959375, "Union Theological Seminary"),
        Stop("bucal", "Bucal", "Sampaloc II", 14.282902, 120.960731),
        Stop("new-era", "New Era", "Sampaloc II", 14.279156, 120.963277),
        Stop("washington", "Washington", "Sampaloc III", 14.271048, 120.966744),
        Stop("malinta", "Malinta", "Sampaloc IV", 14.267469, 120.968066),

        // Sabang & Dasmariñas Bayan Corridor (North -> South along Don Placido Campos Ave)
        Stop("dentonville", "Dentonville", "Sabang", 14.355545, 120.922516),
        Stop("lto", "LTO Sabang", "Sabang", 14.349428, 120.924467, "LTO"),
        Stop("parklane", "Parklane", "Sabang", 14.347163, 120.924604),
        Stop("sabang", "Sabang", "Sabang", 14.342539, 120.926766),
        Stop("san-jose", "San Jose", "San Jose", 14.336388, 120.929602),
        Stop("mangubat-guevarra", "Mangubat / Guevarra", "Zone I", 14.330770, 120.932065, "N. Guevarra", "Mangubat"),
        Stop("dasma-bayan", "Dasma Bayan", "Zone I", 14.326750, 120.936300,
            "Dasmariñas Bayan", "Bayan", "Dasmariñas City Hall"),
        Stop("malihan", "Malihan", "Zone I", 14.324793, 120.934037),
        Stop("villa-catalina", "Villa Catalina", "San Agustin", 14.319609, 120.939567),

        // Salitran - Salawag (Jose Abad Santos Ave Eastbound)
        Stop("crispulo-aguinaldo", "Crispulo Aguinaldo", "Salitran", 14.350382, 120.937864),
        Stop("congressional-ave", "Congressional Ave.", "Burol", 14.351401, 120.944181, "Congressional Arc"),
        Stop("montclair", "Montclair", "Salawag", 14.351798, 120.951875),
        Stop("garden-grove", "Garden Grove", "Salawag", 14.351397, 120.955570),
        Stop("carlos-trinidad", "Carlos Trinidad", "Salawag", 14.351104, 120.957566),
        Stop("orchard", "Orchard", "Salawag", 14.349942, 120.967204),
        Stop("fairway-view", "Fairway View", "Salawag", 14.350007, 120.972214),
        Stop("pasong-tinto", "Pasong Tinto", "Salawag", 14.353637, 120.980909),

        // Molino - Paliparan Road Corridor (North -> South inside DC)
        Stop("the-district-dasma", "The District Dasmariñas", "Salawag", 14.359580, 120.982448, "The District"),
        Stop("sta-catalina", "Sta. Catalina", "Salawag", 14.355080, 120.981337),
        Stop("salawag", "Salawag Crossing", "Salawag", 14.346590, 120.981447, "Salawag"),
        Stop("golden-city", "Golden City", "Salawag", 14.344972, 120.981765),
        Stop("govermont", "Govermont", "Salawag", 14.342119, 120.983746),
        Stop("armstrong", "Armstrong", "Salawag", 14.335242, 120.985939),
        Stop("sta-cecilia", "Sta. Cecilia", "Salawag", 14.330380, 120.987819),
        Stop("mabuhay-homes", "Mabuhay Homes", "Salawag", 14.328183, 120.988067),
        Stop("vista-ave", "Vista Ave.", "Salawag", 14.322944, 120.984555),
        Stop("paliparan", "Paliparan Crossing", "Paliparan", 14.320408, 120.985002,
            "Paliparan", "Paliparan III", "Jollibee Paliparan"),
        Stop("san-marino", "San Marino", "Salawag", 14.314725, 120.986826),
        Stop("pook", "Pook", "Paliparan", 14.310226, 120.988337),
        Stop("paliparan-2", "Paliparan 2", "Paliparan", 14.296347, 120.990717),
        Stop("molino-paliparan", "Molino-Paliparan South", "Paliparan", 14.288420, 120.988330, "Molino"),

        // Gov. D. Mangubat Ave. (Burol Corridor, snapped to public boulevard)
        Stop("dlsumc", "DLSUMC", "Burol", 14.326778, 120.943300, "De La Salle Medical Center"),
        Stop("eac", "EAC Dasmariñas", "Burol", 14.326893, 120.946161, "EAC", "Blvd Rd"),
        Stop("villa-isabel", "Villa Isabel", "Burol", 14.326898, 120.948216),
        Stop("burol-main", "Burol Main", "Burol", 14.327432, 120.951977),
        Stop("promenade", "Promenade", "Burol", 14.327922, 120.955523),
        Stop("dlsu-d", "DLSU-D", "DBB", 14.325698, 120.961391,
            "De La Salle University", "DLSU", "DLSU-Dasmariñas", "Dasmariñas Integrated High School"),
        Stop("kadiwa", "Kadiwa", "DBB", 14.328704, 120.958882, "Kadiwa Market"),

        // DBB Spine (North -> South along Congressional Ave. & East Branches)
        Stop("cardinal", "Cardinal", "DBB", 14.346227, 120.946153),
        Stop("south-garden", "South Garden", "DBB", 14.342554, 120.947681),
        Stop("st-peter", "St. Peter", "DBB-G", 14.340387, 120.948556),
        Stop("dbb-g", "DBB-G", "DBB-G", 14.340757, 120.955431, "Area G", "San Simon"),
        Stop("san-miguel", "San Miguel", "DBB", 14.337851, 120.950751),
        Stop("arena", "Arena", "DBB-1", 14.334136, 120.954001),
        Stop("dbb-1", "DBB-1", "DBB-1", 14.330320, 120.954740, "Area 1", "Area B"),
        Stop("h-2", "H-2", "DBB", 14.331660, 120.956169),
        Stop("windward-hills", "Windward Hills", "DBB", 14.324700, 120.962268),
        Stop("pagamutan", "Pagamutan ng Dasmariñas", "DBB", 14.323892, 120.962981, "Pagamutan"),
        Stop("sta-fe", "Sta. Fe", "DBB", 14.320058, 120.963831),
        Stop("fatima", "Fatima", "DBB-E", 14.317749, 120.964434, "Area E"),
        Stop("s-francisco-s-mateo", "S. Francisco / S. Mateo", "DBB-C", 14.312846, 120.966493),
        Stop("torres-ave", "Torres Ave.", "DBB-C", 14.316392, 120.970564),
        Stop("sta-cristina-dbb-c", "Sta. Cristina / DBB-C", "DBB-C", 14.321180, 120.969900,
            "DBB-C", "Area C", "Sta. Cristina"),
        Stop("luaviminda", "Luaviminda", "DBB-D", 14.314901, 120.966800),
        Stop("helping-dbb-d", "Helping / DBB-D", "DBB-D", 14.309620, 120.968810,
            "DBB-D", "Area D", "Helping"),

        // Burol Main -> Area D -> Paliparan Connector
        Stop("summerwind", "Summerwind", "Burol", 14.320867, 120.954095),
        Stop("sta-maria", "Sta. Maria", "Burol", 14.319669, 120.954338),
        Stop("san-antonio-dp", "San Antonio DP", "San Antonio", 14.318370, 120.958073),
        Stop("emmanuel-bergado", "Emmanuel Bergado", "Emmanuel Bergado", 14.315120, 120.957879),
        Stop("san-luis", "San Luis", "San Luis", 14.311986, 120.962629),
        Stop("bautista", "Bautista", "San Isidro", 14.312775, 120.972332),
        Stop("victoria-reyes", "Victoria Reyes", "Victoria Reyes", 14.318136, 120.976313),

        // Governor's Drive Corridor (West -> East inside DC, snapped to highway centerline)
        Stop("fcie", "FCIE", "Langkaan", 14.281326, 120.934278, "First Cavite Industrial Estate"),
        Stop("villa-dona", "Villa Dona", "Langkaan", 14.291328, 120.933173),
        Stop("langkaan", "Langkaan", "Langkaan", 14.294075, 120.939926),
        Stop("tierra-vista", "Tierra Vista", "Langkaan", 14.294864, 120.942580),
        Stop("metrogate", "Metrogate / Mesiu", "Sampaloc", 14.301018, 120.952990, "Metrogate", "Mesiu"),
        Stop("sm-city", "SM City Dasmariñas", "Sampaloc I", 14.302034, 120.956901,
            "SM City Dasmarinas", "SM Dasma", "SM City"),
        Stop("st-charbel", "St. Charbel", "Sampaloc", 14.297366, 120.965980),
        Stop("manila-memorial", "Manila Memorial", "Sampaloc", 14.291600, 120.973077),
        Stop("piela", "Piela", "Sampaloc III", 14.290546, 120.978332),
        Stop("island-park", "Island Park", "Paliparan", 14.290217, 120.981817),
        Stop("pacific-parkplace", "Pacific Parkplace", "Paliparan", 14.288947, 120.984931),
        Stop("unitop", "Unitop Paliparan", "Paliparan", 14.286646, 120.987567, "Unitop"),
        Stop("technopark", "Technopark", "Paliparan", 14.286507, 120.992782)
    ];

    private static TransitStop Stop(
        string id,
        string name,
        string area,
        double latitude,
        double longitude,
        params string[] aliases)
    {
        return new TransitStop(id, name, area, latitude, longitude, aliases);
    }
}
