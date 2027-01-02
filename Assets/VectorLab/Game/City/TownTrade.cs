using System;
using System.Collections.Generic;
using UnityEngine;

namespace VectorLab.Research
{
    // What the player owns: money at the bank and in the pocket, and what is owed.
    public sealed class TownWallet
    {
        public const int Start=3000000,MostLoan=10000000;
        public int Account{get;private set;}=Start;
        public int Cash{get;private set;}=60000;
        public int Loan{get;private set;}
        public int Spent{get;private set;}
        public int Earned{get;private set;}
        public void Earn(int won){if(won<=0)return;Account+=won;Earned+=won;}
        // With the card, and with cash when the account has not enough. False when neither has.
        public bool Pay(int won){if(won<0)return false;if(Account>=won)Account-=won;else if(Cash>=won)Cash-=won;else return false;Spent+=won;return true;}
        public bool PayCash(int won){if(won<0||Cash<won)return false;Cash-=won;Spent+=won;return true;}
        public bool Withdraw(int won){if(won<=0||Account<won)return false;Account-=won;Cash+=won;return true;}
        public bool Deposit(int won){if(won<=0||Cash<won)return false;Cash-=won;Account+=won;return true;}
        public bool Borrow(int won){if(won<=0||Loan+won>MostLoan)return false;Loan+=won;Account+=won;return true;}
        public int Repay(){int won=Math.Min(Loan,Account);Loan-=won;Account-=won;return won;}
        public void Restore(int account,int cash,int loan){Account=Math.Max(0,account);Cash=Math.Max(0,cash);Loan=Math.Max(0,Math.Min(MostLoan,loan));}
    }
    // Something for sale. Its name in both languages of the game, its price, how it looks, and how long the kitchen needs.
    public sealed class TownItem
    {
        public enum Look { Burger, Fries, Cola, Coffee, Ice, Cake, Bread, Stew, Rice, Noodles, Gimbap, Chicken, Beer, Water, Fruit, Snack, Medicine, Box, Book, Cloth, Flowers, Umbrella, GreenUmbrella }
        public readonly string Korean,English;public readonly int Won;public readonly Look Shape;public readonly float Cooks;
        public TownItem(string korean,string english,int won,Look shape,float cooks=0){Korean=korean;English=english;Won=won;Shape=shape;Cooks=cooks;}
        public bool Eaten=>Shape<=Look.Medicine;
        public bool Umbrella=>Shape>=Look.Umbrella;
        public bool Drunk=>Shape==Look.Cola||Shape==Look.Coffee||Shape==Look.Beer||Shape==Look.Water;
        // How often one bites or sips before it is gone.
        public int Bites{get{switch(Shape){case Look.Medicine:return 1;case Look.Coffee:case Look.Water:case Look.Cola:case Look.Beer:return 4;case Look.Stew:case Look.Rice:case Look.Noodles:return 7;case Look.Cake:case Look.Bread:case Look.Ice:case Look.Fruit:return 4;default:return 6;}}}
        // Eaten with a spoon from the bowl and not held in the hand.
        public bool Bowl=>Shape==Look.Stew||Shape==Look.Rice||Shape==Look.Noodles||Shape==Look.Cake;
        public string Name(bool korean)=>korean?Korean:English;
    }
    public static class TownMenus
    {
        private static TownItem I(string k,string e,int won,TownItem.Look look,float cooks=0)=>new TownItem(k,e,won,look,cooks);
        public static readonly TownItem[] Burger={I("벡터버거 세트","Vector burger set",8900,TownItem.Look.Burger,9),I("치즈버거","Cheeseburger",5200,TownItem.Look.Burger,7),I("불고기버거","Bulgogi burger",4800,TownItem.Look.Burger,7),I("치킨 조각","Chicken pieces",6500,TownItem.Look.Chicken,8),I("감자튀김","Fries",2500,TownItem.Look.Fries,5),I("콜라","Cola",2000,TownItem.Look.Cola,2),I("아이스크림","Ice cream",1500,TownItem.Look.Ice,2)};
        public static readonly TownItem[] Coffee={I("아메리카노","Americano",4500,TownItem.Look.Coffee,5),I("카페라테","Latte",5000,TownItem.Look.Coffee,6),I("아이스티","Iced tea",4800,TownItem.Look.Cola,4),I("치즈케이크","Cheesecake",6500,TownItem.Look.Cake,2),I("크루아상","Croissant",4200,TownItem.Look.Bread,3),I("아이스크림","Ice cream",3800,TownItem.Look.Ice,2)};
        public static readonly TownItem[] Korean={I("김치찌개","Kimchi stew",9000,TownItem.Look.Stew,10),I("비빔밥","Bibimbap",10000,TownItem.Look.Rice,9),I("칼국수","Noodle soup",8500,TownItem.Look.Noodles,9),I("갈비탕","Beef rib soup",13000,TownItem.Look.Stew,11),I("해물파전","Seafood pancake",14000,TownItem.Look.Cake,9),I("식혜","Rice drink",3000,TownItem.Look.Cola,2)};
        public static readonly TownItem[] Kitchen={I("토마토 파스타","Tomato pasta",14000,TownItem.Look.Noodles,10),I("버섯 리소토","Mushroom risotto",15500,TownItem.Look.Rice,11),I("수제 버거","House burger",13500,TownItem.Look.Burger,9),I("양송이 수프","Mushroom soup",7000,TownItem.Look.Stew,6),I("레모네이드","Lemonade",5500,TownItem.Look.Cola,3),I("하우스 맥주","House beer",7000,TownItem.Look.Beer,2)};
        public static readonly TownItem[] Snacks={I("떡볶이","Rice cakes in sauce",4500,TownItem.Look.Stew,6),I("김밥","Gimbap",3500,TownItem.Look.Gimbap,4),I("라면","Ramen",4000,TownItem.Look.Noodles,6),I("어묵 국물","Fish cake soup",2000,TownItem.Look.Stew,3),I("튀김","Fritters",3500,TownItem.Look.Chicken,5),I("사이다","Lemon soda",2000,TownItem.Look.Cola,1)};
        public static readonly TownItem[] Bakery={I("소금빵","Salt bread",3200,TownItem.Look.Bread,1),I("크루아상","Croissant",3900,TownItem.Look.Bread,1),I("생크림 케이크","Cream cake",6500,TownItem.Look.Cake,2),I("우유","Milk",2500,TownItem.Look.Water,1)};
        public static readonly TownItem[] Pub={I("황금 치킨","Fried chicken",19000,TownItem.Look.Chicken,11),I("생맥주","Draught beer",4500,TownItem.Look.Beer,2),I("감자튀김","Fries",6000,TownItem.Look.Fries,6),I("콜라","Cola",2500,TownItem.Look.Cola,1)};
        public static readonly TownItem[] School={I("오늘의 급식","Lunch of the day",5500,TownItem.Look.Rice,4),I("국수","Noodles",4500,TownItem.Look.Noodles,5),I("샌드위치","Sandwich",3500,TownItem.Look.Bread,2),I("우유","Milk",1000,TownItem.Look.Water,1),I("과일 컵","Fruit",2000,TownItem.Look.Fruit,1)};
        public static readonly TownItem[] Sushi={I("모둠 초밥","Assorted sushi",14000,TownItem.Look.Rice,6),I("연어 초밥","Salmon sushi",15000,TownItem.Look.Rice,6),I("돈코츠 라멘","Tonkotsu ramen",10000,TownItem.Look.Noodles,5),I("수타 우동","Udon noodles",8500,TownItem.Look.Noodles,5),I("녹차","Green tea",2000,TownItem.Look.Water,1)};
        public static readonly TownItem[] FoodCourt={Korean[1],Burger[0],Snacks[0],Kitchen[0],Burger[5],Coffee[0]};
        public static readonly TownItem[] Fridge={I("생수","Water",0,TownItem.Look.Water),I("사과","Apple",0,TownItem.Look.Fruit),I("김밥 한 줄","Gimbap",0,TownItem.Look.Gimbap),I("콜라","Cola",0,TownItem.Look.Cola)};
        // What the halls serve; null where there is nothing to eat.
        public static TownItem[] Of(ShopRooms.Fit fit)
        {
            switch(fit)
            {
                case ShopRooms.Fit.Burger:case ShopRooms.Fit.BurgerUp:return Burger;case ShopRooms.Fit.Coffee:case ShopRooms.Fit.CoffeeUp:case ShopRooms.Fit.Roof:case ShopRooms.Fit.BookCafe:case ShopRooms.Fit.BookUp:case ShopRooms.Fit.Cafe:return Coffee;case ShopRooms.Fit.Korean:case ShopRooms.Fit.Food:return Korean;
                case ShopRooms.Fit.Sushi:return Sushi;case ShopRooms.Fit.Kitchen:return Kitchen;case ShopRooms.Fit.Snacks:return Snacks;case ShopRooms.Fit.Bakery:return Bakery;case ShopRooms.Fit.Pub:return Pub;case ShopRooms.Fit.School:case ShopRooms.Fit.Campus:return School;case ShopRooms.Fit.FoodCourt:case ShopRooms.Fit.Hyper:return FoodCourt;default:return null;
            }
        }
        private static readonly TownItem[] crisps={I("새우 과자","Prawn crackers",1500,TownItem.Look.Snack),I("감자칩","Crisps",1700,TownItem.Look.Snack),I("초코 비스킷","Chocolate biscuits",2200,TownItem.Look.Snack)},ramen={I("봉지라면 5개","Ramen, five packs",4300,TownItem.Look.Box),I("즉석밥","Instant rice",1800,TownItem.Look.Rice),I("시리얼","Cereal",5900,TownItem.Look.Box)},
            tins={I("콜라","Cola",1500,TownItem.Look.Cola),I("캔커피","Tinned coffee",1200,TownItem.Look.Coffee),I("참치 통조림","Tuna",2900,TownItem.Look.Box)},bottles={I("생수","Water",950,TownItem.Look.Water),I("오렌지 주스","Orange juice",3200,TownItem.Look.Water),I("간장","Soy sauce",4500,TownItem.Look.Box)},cups={I("컵라면","Cup noodles",1300,TownItem.Look.Noodles),I("요구르트","Yoghurt",1900,TownItem.Look.Ice)},
            boxes={I("칫솔 세트","Toothbrushes",4900,TownItem.Look.Box),I("비누","Soap",2500,TownItem.Look.Box),I("반창고","Plasters",2000,TownItem.Look.Box)},house={I("주방 세제","Washing-up liquid",3800,TownItem.Look.Box),I("세탁 세제","Washing powder",9800,TownItem.Look.Box),I("샴푸","Shampoo",6900,TownItem.Look.Box)},cold={I("삼각김밥","Rice ball",1500,TownItem.Look.Gimbap),I("우유","Milk",2900,TownItem.Look.Water),I("아이스크림","Ice cream",1200,TownItem.Look.Ice),I("맥주","Beer",2700,TownItem.Look.Beer)},
            fruit={I("사과","Apple",1500,TownItem.Look.Fruit),I("귤 한 봉지","Tangerines",5900,TownItem.Look.Fruit),I("배추","Cabbage",4500,TownItem.Look.Box),I("토마토","Tomatoes",3900,TownItem.Look.Fruit)},books={I("소설","Novel",15000,TownItem.Look.Book),I("만화책","Comic",7000,TownItem.Look.Book),I("지도책","Atlas",12000,TownItem.Look.Book)},cloth={I("티셔츠","T-shirt",19000,TownItem.Look.Cloth),I("니트","Jumper",49000,TownItem.Look.Cloth),I("운동화","Trainers",79000,TownItem.Look.Cloth)},
            drugs={I("감기약","Cold medicine",5000,TownItem.Look.Medicine),I("비타민 음료","Vitamin drink",1500,TownItem.Look.Water),I("반창고","Plasters",2000,TownItem.Look.Box)},flowers={I("장미 다발","Roses",15000,TownItem.Look.Flowers),I("해바라기","Sunflower",6000,TownItem.Look.Flowers),I("작은 화분","Pot plant",9000,TownItem.Look.Flowers)},
            stationery={I("노트","Notebook",2500,TownItem.Look.Book),I("볼펜 세트","Pen set",3500,TownItem.Look.Box),I("색지 묶음","Craft paper",4000,TownItem.Look.Box)},
            pet={I("반려동물 간식","Pet treats",6500,TownItem.Look.Snack),I("사료 1kg","Pet food 1kg",12000,TownItem.Look.Box),I("장난감 공","Toy ball",4500,TownItem.Look.Box)},
            tech={I("충전 케이블","Charging cable",9000,TownItem.Look.Box),I("보조배터리","Power bank",29000,TownItem.Look.Box),I("휴대폰 케이스","Phone case",15000,TownItem.Look.Box)},
            optics={I("안경 닦이 세트","Lens care kit",3000,TownItem.Look.Box),I("블루라이트 안경","Blue-light glasses",35000,TownItem.Look.Box),I("선글라스","Sunglasses",49000,TownItem.Look.Box)},
            music={I("기타 줄 세트","Guitar strings",12000,TownItem.Look.Box),I("LP 레코드","Vinyl LP",38000,TownItem.Look.Book),I("피크 세트","Pick set",4000,TownItem.Look.Box)},
            hardware={I("드라이버 세트","Screwdriver set",14000,TownItem.Look.Box),I("페인트 1L","Paint 1L",18000,TownItem.Look.Box),I("절연 테이프","Insulation tape",2500,TownItem.Look.Box)},
            laundry={I("세탁 세제 1회분","Single detergent",1000,TownItem.Look.Box),I("섬유유연제","Fabric softener",1000,TownItem.Look.Box),I("건조기 시트","Dryer sheet",1000,TownItem.Look.Box)},
            gym={I("이온음료","Sports drink",2000,TownItem.Look.Water),I("단백질 바","Protein bar",2500,TownItem.Look.Snack),I("운동 수건","Gym towel",6000,TownItem.Look.Cloth)},
            photo={I("네컷 앨범","Photo album",8000,TownItem.Look.Book),I("미니 액자","Mini frame",5000,TownItem.Look.Box),I("포토 스티커","Photo stickers",3000,TownItem.Look.Box)},
            hair={I("헤어 에센스","Hair essence",16000,TownItem.Look.Box),I("브러시","Hairbrush",8000,TownItem.Look.Box),I("헤어 왁스","Hair wax",12000,TownItem.Look.Box)};
        // What lies on a shelf, by the picture of its goods in Goods.png and the shop it stands in.
        public static TownItem[] Shelf(int sheet,ShopRooms.Fit fit)
        {
            switch(fit)
            {
                case ShopRooms.Fit.Pharmacy:return drugs;case ShopRooms.Fit.Flowers:return flowers;case ShopRooms.Fit.Bakery:return Bakery;
                case ShopRooms.Fit.Stationery:return stationery;case ShopRooms.Fit.Pet:return pet;case ShopRooms.Fit.Electronics:return tech;
                case ShopRooms.Fit.Optician:return optics;case ShopRooms.Fit.Music:return music;case ShopRooms.Fit.Hardware:return hardware;
                case ShopRooms.Fit.Laundry:return laundry;case ShopRooms.Fit.Gym:return gym;case ShopRooms.Fit.Photo:return photo;case ShopRooms.Fit.Hair:return hair;
            }
            switch(sheet){case 16:return crisps;case 17:return ramen;case 18:return tins;case 19:return bottles;case 20:return cups;case 21:return boxes;case 22:return house;case 23:case 24:case 25:return books;case 26:case 27:return cold;case 28:case 29:case 30:case 31:case 56:case 57:case 58:return cloth;case 32:case 33:case 34:case 35:return fruit;default:return crisps;}
        }
    }
    // One order from the choice to the empty tray.
    public sealed class TownOrder
    {
        public enum State { Choosing, Cooking, Ready, Served, Eaten }
        public readonly List<TownItem> Items=new List<TownItem>();
        public State Now{get;private set;}
        public int Number{get;private set;}
        public double ReadyAt{get;private set;}
        // To take away, or brought to the table.
        public bool ToGo,AtTable;
        // Bites taken of each.
        private readonly List<int> bites=new List<int>();
        private static int numbers=100;
        public int Sum{get{int won=0;foreach(var i in Items)won+=i.Won;return won;}}
        public int Count(TownItem item){int n=0;foreach(var i in Items)if(i==item)n++;return n;}
        public const int Most=6;
        public bool Add(TownItem item){if(Now!=State.Choosing||Items.Count>=Most)return false;Items.Add(item);bites.Add(0);return true;}
        public bool Remove(){if(Now!=State.Choosing||Items.Count==0)return false;Items.RemoveAt(Items.Count-1);bites.RemoveAt(bites.Count-1);return true;}
        // Paid: the kitchen begins. Several dishes are made side by side.
        public bool Place(TownWallet wallet,double time,bool cash=false)
        {
            if(Now!=State.Choosing||Items.Count==0||!(cash?wallet.PayCash(Sum):wallet.Pay(Sum)))return false;float longest=0;foreach(var i in Items)longest=Math.Max(longest,i.Cooks);
            ReadyAt=time+3+longest+Items.Count*.8;Number=numbers=numbers>=199?101:numbers+1;Now=State.Cooking;return true;
        }
        public bool Step(double time){if(Now!=State.Cooking||time<ReadyAt)return false;Now=State.Ready;return true;}
        public bool Serve(){if(Now!=State.Ready)return false;Now=State.Served;return true;}
        // What is left of one, 1 to 0.
        public float Left(int i)=>1-bites[i]/(float)Items[i].Bites;
        // The next one to eat: food first, with a drink in between. -1 when all is gone.
        public int Next(int turn)
        {
            int drink=-1,food=-1;for(int i=0;i<Items.Count;i++)if(Items[i].Eaten&&bites[i]<Items[i].Bites){if(Items[i].Drunk){if(drink<0)drink=i;}else if(food<0)food=i;}
            return food<0?drink:drink>=0&&turn%3==2?drink:food;
        }
        public void Bite(int i){if(Now!=State.Served||i<0||bites[i]>=Items[i].Bites)return;bites[i]++;if(Next(0)<0)Now=State.Eaten;}
    }
    // The way of a car through a drive-thru: order, pay, receive, in that order.
    public sealed class DriveThru
    {
        public enum Stop { None, Order, Pay, Fetch }
        public SpatialCityVenues.Site Site;public TownOrder Order;public Stop Next=Stop.Order;public bool Paid;
        public static Vector3 At(SpatialCityVenues.Site s,Stop stop)=>stop==Stop.Order?s.OnLot(SpatialCityVenues.StopBack,SpatialCityVenues.LaneSide):stop==Stop.Pay?s.OnLot(SpatialCityVenues.LaneBack,0):s.OnLot(SpatialCityVenues.StopBack,-SpatialCityVenues.LaneSide);
        public const float Reach=2.6f;
        // The stop the car stands at, by its middle; the right way round only.
        public static Stop Where(SpatialCityVenues.Site s,Vector3 car,Vector3 heading)
        {
            foreach(var stop in new[]{Stop.Order,Stop.Pay,Stop.Fetch})
            {
                var d=car-At(s,stop);var way=stop==Stop.Order?Vector3.left:stop==Stop.Pay?Vector3.back:Vector3.right;float along=Math.Abs(Vector3.Dot(d,way)),across=Math.Abs(d.x*way.z-d.z*way.x);
                if(along<Reach&&across<1.3f&&Vector3.Dot(new Vector3(heading.x,0,heading.z).normalized,way)>.8f)return stop;
            }
            return Stop.None;
        }
        // The middle line of the lane from the street and back to it, for whoever drives it without a player.
        public static Vector3[] Line(SpatialCityVenues.Site s)
        {
            const float r=5.2f;float side=SpatialCityVenues.LaneSide,back=SpatialCityVenues.LaneBack;var list=new List<Vector3>{s.OnLot(-2,side)};list.Add(s.OnLot(back-r,side));
            for(int i=1;i<=8;i++){double a=Math.PI*.5*i/8;list.Add(s.OnLot(back-r+r*(float)Math.Sin(a),side-r+r*(float)Math.Cos(a)));}list.Add(s.OnLot(back,-side+r));
            for(int i=1;i<=8;i++){double a=Math.PI*.5*i/8;list.Add(s.OnLot(back-r+r*(float)Math.Cos(a),-side+r-r*(float)Math.Sin(a)));}list.Add(s.OnLot(-2,-side));return list.ToArray();
        }
    }
}
