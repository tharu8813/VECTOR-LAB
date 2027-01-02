using System;

namespace VectorLab.Research
{
    // Administrative districts (행정구역) dividing the entire Seoyul metropolitan world:
    // four urban autonomous districts (자치구) inside the fixed Seoul ring road, plus five
    // surrounding radial districts and townships (구/면) shaped by natural coastline, rivers, and ridges.
    public static class WorldDistricts
    {
        public enum Kind { Gu, Myeon }

        public sealed class District
        {
            public string Id, Korean, English, RegionKo, RegionEn;
            public Kind Kind;
            public double LabelX, LabelZ;
            public float R, G, B;
            // Closed polygon outline (x, z pairs) drawn on the large map.
            public (double X, double Z)[] Border;
            public string Name(bool korean) => korean ? Korean : English;
            public string FullName(bool korean) => korean ? RegionKo + " " + Korean : English + ", " + RegionEn;
        }

        public static readonly District[] All =
        {
            // ---- Four urban districts inside the Seoul Ring Road (x = -650..2490, z = -480..490) ----
            new District
            {
                Id = "SeoyulGu", Korean = "서율구", English = "Seoyul-gu",
                RegionKo = "서율시", RegionEn = "Seoyul", Kind = Kind.Gu,
                LabelX = -80, LabelZ = 20, R = .38f, G = .66f, B = .96f,
                Border = new[] { (-650.0, -480.0), (490.0, -480.0), (490.0, 490.0), (-650.0, 490.0) }
            },
            new District
            {
                Id = "HanbitGu", Korean = "한빛구", English = "Hanbit-gu",
                RegionKo = "서율시", RegionEn = "Seoyul", Kind = Kind.Gu,
                LabelX = 1005, LabelZ = 35, R = .92f, G = .66f, B = .32f,
                Border = new[] { (490.0, -480.0), (1519.0, -480.0), (1519.0, 490.0), (490.0, 490.0) }
            },
            new District
            {
                Id = "JongnoGu", Korean = "종로구", English = "Jongno-gu",
                RegionKo = "서율시", RegionEn = "Seoyul", Kind = Kind.Gu,
                LabelX = 1800, LabelZ = 50, R = .88f, G = .44f, B = .48f,
                Border = new[] { (1519.0, -480.0), (2060.0, -480.0), (2060.0, 490.0), (1519.0, 490.0) }
            },
            new District
            {
                Id = "HangnimGu", Korean = "학림구", English = "Hangnim-gu",
                RegionKo = "서율시", RegionEn = "Seoyul", Kind = Kind.Gu,
                LabelX = 2275, LabelZ = 15, R = .48f, G = .78f, B = .56f,
                Border = new[] { (2060.0, -480.0), (2490.0, -480.0), (2490.0, 490.0), (2060.0, 490.0) }
            },

            // ---- Five radial outer districts & townships ----
            new District
            {
                Id = "NamsanGu", Korean = "남산구", English = "Namsan-gu",
                RegionKo = "서율시", RegionEn = "Seoyul", Kind = Kind.Gu,
                LabelX = 520, LabelZ = 1280, R = .42f, G = .76f, B = .46f,
                Border = new[] { (-1180.0, 490.0), (2490.0, 490.0), (2820.0, 820.0), (2860.0, 2350.0), (-1280.0, 2350.0) }
            },
            new District
            {
                Id = "InmanGu", Korean = "인만구", English = "Inman-gu",
                RegionKo = "서율시", RegionEn = "Seoyul", Kind = Kind.Gu,
                LabelX = -3950, LabelZ = -1150, R = .32f, G = .74f, B = .92f,
                Border = new[] { (-5850.0, -2950.0), (-920.0, -2950.0), (-650.0, -480.0), (-650.0, 490.0), (-1180.0, 490.0), (-1280.0, 2350.0), (-5850.0, 2350.0) }
            },
            new District
            {
                Id = "CheongryongGu", Korean = "청룡구", English = "Cheongryong-gu",
                RegionKo = "서율시", RegionEn = "Seoyul", Kind = Kind.Gu,
                LabelX = 1280, LabelZ = -1520, R = .72f, G = .58f, B = .94f,
                Border = new[] { (-920.0, -2950.0), (2740.0, -2950.0), (2780.0, -680.0), (2490.0, -480.0), (-650.0, -480.0) }
            },
            new District
            {
                Id = "HaetsalMyeon", Korean = "햇살면", English = "Haetsal-myeon",
                RegionKo = "서율군", RegionEn = "Seoyul County", Kind = Kind.Myeon,
                LabelX = 3980, LabelZ = 820, R = .94f, G = .78f, B = .30f,
                Border = new[] { (2490.0, -480.0), (2780.0, -480.0), (5250.0, -420.0), (5250.0, 2350.0), (2860.0, 2350.0), (2820.0, 820.0), (2490.0, 490.0) }
            },
            new District
            {
                Id = "SolbatMyeon", Korean = "솔밭면", English = "Solbat-myeon",
                RegionKo = "서율군", RegionEn = "Seoyul County", Kind = Kind.Myeon,
                LabelX = 3820, LabelZ = -1680, R = .40f, G = .80f, B = .66f,
                Border = new[] { (2740.0, -2950.0), (5250.0, -2950.0), (5250.0, -420.0), (2780.0, -480.0), (2780.0, -680.0) }
            },
        };

        public static District At(double x, double z)
        {
            if (!SpatialCity.Seoul) return All[0];
            // Inside the Seoul Ring Road: four autonomous districts.
            if (x >= -650 && x <= 2490 && z >= -480 && z <= 490)
            {
                if (x < 490) return All[0];      // 서율구
                if (x < 1519) return All[1];     // 한빛구
                if (x < 2060) return All[2];     // 종로구
                return All[3];                   // 학림구
            }
            // West coast and Inman Airport bay.
            if (x < -650 && z < 490 || x < -1180) return All[5]; // 인만구
            // North mountain belt (Namsan).
            if (z >= 490 && x < 2750) return All[4];             // 남산구
            // South gateway & proving ground district.
            if (z < -480 && x < 2750) return All[6];             // 청룡구
            // Eastern river valley: north = 햇살면, south = 솔밭면.
            return z >= -450 ? All[7] : All[8];
        }
    }
}
