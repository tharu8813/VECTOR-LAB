// Written by tools/SurfaceMaps/shops.cjs from shops.txt.
namespace VectorLab.Research
{
    public static partial class SpatialCityScenery
    {
        public const int ShopKinds=52,Lobbies=4,SignRows=26;
        // Name over the door, how the room is fitted out, what is sold, and how the sign is made.
        private static readonly string[] shopNames={"해오름약국","별빛커피","초록편의점","한솔서점","달토끼분식","웃는치과의원","푸른바다횟집","우리빵집","산들꽃집","행운부동산","명가설렁탕","코끼리문구","맑은안경","모퉁이식당","고운머리방","늘봄세탁소","싱싱과일","청춘호프","황금치킨","온달스포츠","나래옷집","새벽김밥","큰길마트","다온카페","바른한의원","도란도란찻집","구름책방","반짝네일","살롱드봄","밀밭제과","모아24","돌담갈비","손칼국수","온누리봄약국","아뜰리에 린","바다안경원","통하는모바일","화분가게 초록","엄마손만두","골목포차","버블코인빨래방","오후세시","원조순대국","푸른세무회계","동네만화방","바삭통닭","온기국밥","슈가베어","한빛빌딩","대성타워","미래프라자","중앙빌딩"};
        private static readonly int[] fits={7,1,0,2,14,4,3,9,6,4,3,0,13,3,10,12,8,11,11,5,5,14,8,1,4,1,2,4,10,9,0,3,3,7,5,13,13,6,14,11,12,1,3,4,2,11,3,9,15,15,15,15};
        private static readonly int[] interior={7,1,0,2,3,4,3,1,6,4,3,0,4,3,4,4,6,3,3,5,5,3,0,1,4,1,2,4,4,1,0,3,3,7,5,4,4,6,3,3,4,1,3,4,2,3,3,1,4,4,4,4};
        private const string signTypes="PWPDPPMWSPDPDWDPPDPMSPPMSWDPMWPDMPSDPWPDPMPSMPWDSDSD";
    }
}
