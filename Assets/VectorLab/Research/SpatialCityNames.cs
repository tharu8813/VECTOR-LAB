using System;

namespace VectorLab.Research
{
    // What the places of the town are called, one by one; every name is made up. The Korean ones are what stands on the signs
    // (tools/SurfaceMaps/venues.txt and shops.txt), so whoever changes one there changes it here.
    public static class SpatialCityNames
    {
        // The sheet of the signs: four columns, the first half in the two on the left.
        public const int Rows=26,Half=Rows*2,Fuels=94,FuelCount=8;
        public static float Column(int sign)=>(sign%2+(sign<Half?0:2))*.25f;
        public static int Row(int sign)=>sign%Half/2;

        private static readonly string[] first={"벡터은행","이웃마트","모두마트","서율경찰서","푸른종합병원","서율소방서","으뜸카센터","햇살마을아파트","센트럴오피스텔","지하철 1호선","소망교회","새싹초등학교","한솔중학교","푸른고등학교","서율대학교","버거온","카페 이층","테라스키친","책과사람들","모던룩","한옥밥상","구름다방"};
        private static readonly string[] firstEnglish={"Vector Bank","Neighbour Mart","Modu Hypermarket","Seoyul Police Station","Pureun General Hospital","Seoyul Fire Station","Eutteum Garage","Haetsal Village Flats","Central Officetel","Subway Line 1","Somang Church","Saessak Primary School","Hansol Middle School","Pureun High School","Seoyul University","Burger On","Cafe Upstairs","Terrace Kitchen","Books & People","Modern Look","Hanok Table","Cloud Tearoom"};
        // From the sign 52 on.
        private static readonly string[] more={"한가득마트","한산바른병원","은행나무초등학교","별마루중학교","솔빛고등학교","한누리대학교","한산소방서","스카이오피스텔","한산경찰서","푸른언덕교회","번개카센터","온담한정식","달빛마을아파트","푸른숲아파트","한아름아파트","새싹마트","알뜰마트","두루마트","행복장터","골목마트","한마음은행","새길은행","다온은행","올리브테라스","화덕마을","파스타정원","그릴하우스 온","언덕위식탁","커피나무","오늘의커피","달빛로스터스","카페 모음","느린오후","달팽이책방","책마루","종이와커피","옷장속이야기","어반핏","스타일온","하늘정원카페","루프탑 노을","별보는다락",
            "달리자주유소","한길주유소","은하수주유소","새벽별주유소","든든주유소","큰바퀴주유소","푸른길주유소","해돋이주유소"};
        private static readonly string[] moreEnglish={"Hangadeuk Hypermarket","Hansan Bareun Hospital","Ginkgo Primary School","Byeolmaru Middle School","Solbit High School","Hannuri University","Hansan Fire Station","Sky Officetel","Hansan Police Station","Green Hill Church","Lightning Garage","Ondam Korean Table","Moonlight Village Flats","Green Forest Flats","Hanareum Flats","Saessak Mart","Thrifty Mart","Duru Mart","Happy Market","Corner Mart","Hanmaeum Bank","Saegil Bank","Daon Bank","Olive Terrace","Oven Village","Pasta Garden","Grill House On","Table on the Hill","Coffee Tree","Coffee of the Day","Moonlight Roasters","Cafe Moeum","Slow Afternoon","Snail Books","Book Maru","Paper & Coffee","Wardrobe Stories","Urban Fit","Style On","Sky Garden Cafe","Rooftop Sunset","Stargazer Loft",
            "Dallija Fuel","Hangil Fuel","Milky Way Fuel","Dawn Star Fuel","Deundeun Fuel","Big Wheel Fuel","Pureungil Fuel","Sunrise Fuel"};
        private static readonly string[] shops={"Haeoreum Pharmacy","Starlight Coffee","Green Convenience","Hansol Books","Moon Rabbit Snacks","Smile Dental","Blue Sea Sashimi","Uri Bakery","Sandeul Flowers","Lucky Estate Agents","Myeongga Seolleongtang","Elephant Stationery","Clear Optics","Corner Diner","Pretty Hair","Neulbom Laundry","Fresh Fruit","Cheongchun Pub","Golden Chicken","Ondal Sports","Narae Clothes","Dawn Gimbap","Keungil Mart","Daon Cafe","Bareun Clinic","Doran Teahouse","Cloud Books","Twinkle Nails","Salon de Bom","Wheatfield Bakery","Moa24","Stone Wall Ribs","Knife-cut Noodles","Onsaemi Bom Pharmacy","Atelier Rin","Ocean Optics","Tonghaneun Mobile","Plant Shop Green","Mum's Dumplings","Alley Tavern","Bubble Coin Laundry","Three O'Clock","Wonjo Sundaeguk","Pureun Tax Office","Village Comics","Crispy Chicken","Warm Rice Soup","Sugar Bear","Rainbow Fancy","Garam Print & Paper","Wagging Tail Pets","Cozy Pet Grooming","Meow & Woof","Bareun Computers","Smartphone Plaza","Fix Laptop","Soom Pilates","Bodyline Gym","Balance Yoga","Chalkak Four-Cut","That Day Studio","Film Haru","Soriullim Music","Vinyl Records","Harmony Instruments","Haru Sushi","Menya Ramen","Udon Workshop","All-Round Hardware","Seoyul Tool Supply","For Lease","Shop For Rent","Space Available","Hanbit Building","Daseong Tower","Mirae Plaza","Central Building"};
        private static readonly string[] parks={"가온주차타워","솔밭주차장","남문주차장","서편주차장","시장앞주차타워","언덕길주차장","한들주차장","서남주차장","아랫장터주차장","윗장터주차장","큰숲공원주차장","동문주차장","동북주차장","광덕문주차타워","궁앞주차장","남광문주차타워","학림로주차장","동쪽끝주차장","북마을주차장"},parksEnglish={"Gaon Car Tower","Pine Field Parking","South Gate Parking","West Side Parking","Market Car Tower","Hillside Parking","Handeul Parking","South West Parking","Lower Market Parking","Upper Market Parking","Great Forest Parking","East Gate Parking","North East Parking","Gwangdeokmun Car Tower","Palace Front Parking","Namgwangmun Car Tower","Hangnim-ro Parking","Far East Parking","Bukmaeul Parking"};
        // A chain is told apart by where it is.
        private static readonly string[] branches={"중앙점","시장점","한산점","공원점","서율역점","광덕문점"},branchesEnglish={"Central","Market","Hansan","Park","Seoyul Station","Gwangdeokmun"};
        // More of a kind than there are signs: the same house has another branch, in the new centre.
        private static readonly string[] more_={"서율역점","광덕문점","시청점","남광문점","종루점"},moreEnglish_={"Seoyul Station","Gwangdeokmun","City Hall","Namgwangmun","Jongnu"};
        private static string Branch(SpatialCityVenues.Sort sort,int k,bool korean)
        {
            switch(sort)
            {
                case SpatialCityVenues.Sort.Police:return korean?" 서율로지구대":" Seoyullo Post";case SpatialCityVenues.Sort.Fire:return korean?" 서율로119안전센터":" Seoyullo 119 Centre";
                case SpatialCityVenues.Sort.Hospital:return korean?" 서율역분원":" Seoyul Station Branch";case SpatialCityVenues.Sort.Church:return korean?" 서율로예배당":" Seoyullo Chapel";
                case SpatialCityVenues.Sort.Flats:return korean?" "+(k+2)+"단지":" Estate "+(k+2);
            }
            return " "+(korean?more_:moreEnglish_)[k%more_.Length];
        }
        private static int Own(SpatialCityVenues.Sort sort){foreach(var l in later)if(l.Sort==sort)return l.Count+1;return 1;}

        // Which sign the n-th of a kind bears: the first has that of its design, the others follow here.
        private static readonly (SpatialCityVenues.Sort Sort,int From,int Count)[] later=
        {
            (SpatialCityVenues.Sort.Hyper,52,1),(SpatialCityVenues.Sort.Hospital,53,1),(SpatialCityVenues.Sort.School,54,1),(SpatialCityVenues.Sort.Middle,55,1),(SpatialCityVenues.Sort.High,56,1),(SpatialCityVenues.Sort.University,57,1),
            (SpatialCityVenues.Sort.Fire,58,1),(SpatialCityVenues.Sort.Officetel,59,1),(SpatialCityVenues.Sort.Police,60,1),(SpatialCityVenues.Sort.Church,61,1),(SpatialCityVenues.Sort.Garage,62,1),(SpatialCityVenues.Sort.Korean,63,1),
            (SpatialCityVenues.Sort.Flats,64,3),(SpatialCityVenues.Sort.Market,67,5),(SpatialCityVenues.Sort.Bank,72,3),(SpatialCityVenues.Sort.Terrace,75,5),(SpatialCityVenues.Sort.Cafe,80,5),(SpatialCityVenues.Sort.Books,85,3),
            (SpatialCityVenues.Sort.Fashion,88,3),(SpatialCityVenues.Sort.Rooftop,91,3),
        };
        internal static int Board(SpatialCityVenues.Design d,int number)
        {
            if(number>0)foreach(var l in later)if(l.Sort==d.Sort)return number<=l.Count?l.From+number-1:d.Sign;return d.Sign;
        }
        // The board of the school on a block.
        internal static int Sign(SpatialCityVenues.Sort sort,int block){foreach(var s in SpatialCityVenues.All)if(s.Block==block&&s.Sort==sort)return s.Board;return 11;}
        public static string Sign(int sign,bool korean)=>sign<first.Length?(korean?first:firstEnglish)[sign]:(korean?more:moreEnglish)[sign-Half];
        public static string Of(SpatialCityVenues.Site s,bool korean)
        {
            if(s.Sort==SpatialCityVenues.Sort.Metro){string stop=MetroLine.Name(MetroLine.Stop(s),korean);return korean?stop:stop+" Station";}
            string name=Sign(s.Board,korean);return s.Sort==SpatialCityVenues.Sort.Burger?name+" "+(korean?branches:branchesEnglish)[s.Number%branches.Length]:s.Number>=Own(s.Sort)?name+Branch(s.Sort,s.Number-Own(s.Sort),korean):name;
        }
        public static string Shop(int sign,bool korean)=>korean?SpatialCityScenery.ShopName(sign):shops[sign];
        public static string Fuel(int station,bool korean)=>Sign(Fuels+station%FuelCount,korean)+(station<FuelCount?"":korean?" "+more_[station-FuelCount]:" "+moreEnglish_[station-FuelCount]);
        public static string Workshop(int station,bool korean)=>korean?Fuel(station,true).Replace("주유소","정비소"):Fuel(station,false).Replace("Fuel","Motors");
        public static string Parking(int site,bool korean)=>(korean?parks:parksEnglish)[site%parks.Length];
    }

    public static partial class SpatialCityScenery
    {
        public static string ShopName(int sign)=>shopNames[sign];
        // The name of each petrol station along its roof and on the mast with the prices.
        private static void StationNames(Func<Part,float,float,MapBuilder> on)
        {
            for(int k=0;k<SpatialCityStation.Sites.Length;k++)
            {
                var s=SpatialCityStation.Sites[k];int sign=SpatialCityNames.Fuels+k%SpatialCityNames.FuelCount;float x=(float)s.DX,m=(float)s.Middle;var b=on(Part.VenueSign,x+270,m);
                VenueName(b,1,x+280.53f,m,Base+5.475f,5.6f,sign);VenueName(b,2,m-10.63f,x+270.7f,Base+5.475f,5.6f,sign);VenueName(b,3,m+10.63f,x+270.7f,Base+5.475f,5.6f,sign);
                float mast=(float)(s.Edge-s.Walk)-4.4f;foreach(int o in new[]{2,3})VenueName(b,o,m+16.2f+(o==2?-.187f:.187f),mast,Base+4.96f,2.06f,sign);
                // The market and repair bay use the same Korean sign atlas as town shops.
                VenueName(b,1,x+259.84f,m,Base+3.30f,4.1f,1);
                VenueName(b,1,x+260.92f,m+12,Base+3.83f,5.1f,6);
            }
        }
    }
}
