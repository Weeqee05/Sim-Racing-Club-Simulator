using UnityEngine;

namespace Club
{
    public sealed partial class ClubRoom
    {
        const string Shell="1D232B", Webbing="C64525", Suede="424149", SeatWeave="596575";

        void Bucket(Transform t)
        {
            // A single flared bucket with swept-up side walls, bolsters and a recessed foam insert.
            Loft(t,"Carbon monocoque",Shell,.67f,
                S(.27f,.4f,.445f,-.47f),S(.295f,.494f,.55f,-.467f),
                S(.338f,.544f,.614f,-.448f,.038f),S(.399f,.573f,.562f,-.457f,.051f),
                S(.472f,.582f,.36f,-.536f,.195f),S(.527f,.572f,.181f,-.618f,.212f),
                S(.596f,.55f,.131f,-.639f,.166f),S(.714f,.514f,.112f,-.665f,.127f),
                S(.831f,.512f,.111f,-.691f,.137f),S(.947f,.62f,.11f,-.728f,.201f),
                S(.997f,.645f,.11f,-.741f,.192f),S(1.049f,.608f,.108f,-.752f,.158f),
                S(1.118f,.435f,.118f,-.765f,.063f),S(1.169f,.373f,.13f,-.782f,.039f),
                S(1.264f,.346f,.132f,-.8f,.038f),S(1.318f,.284f,.117f,-.812f,.025f),
                S(1.336f,.151f,.091f,-.813f,.011f));
            Loft(t,"Contoured cushion",Suede,.63f,S(.352f,.375f,.451f,-.402f),
                S(.383f,.443f,.519f,-.397f),S(.424f,.446f,.504f,-.394f),
                S(.443f,.407f,.432f,-.384f),S(.449f,.33f,.29f,-.377f));
            for (int j=0;j<5;j++)
                Detail(t,"Seat pleat",0,.448f,-.493f+j*.067f,.345f,.031f,.066f,SeatWeave,.014f,3);
            Loft(t,"Lumbar pad",SeatWeave,.69f,S(.423f,.364f,.121f,-.548f),S(.526f,.422f,.182f,-.554f,.068f),
                S(.615f,.387f,.151f,-.568f,.057f),S(.771f,.35f,.147f,-.597f,.05f),
                S(.879f,.346f,.15f,-.629f,.045f),S(.946f,.323f,.147f,-.637f,.036f),
                S(1.014f,.269f,.118f,-.679f,.032f));
            // Raised centre panels follow the lumbar rake. Recessed breaks let the foam flex.
            for(int j=0;j<5;j++)
            {
                float y=.607f+.073f*j;
                Detail(t,"Lumbar pleat",0,y,-.491f-.185f*(y-.607f),
                    .21f-.009f*j,.072f,.034f,SeatWeave,.016f,-10);
            }
            Loft(t,"Neck roll",Suede,.78f,S(1.109f,.187f,.088f,-.721f),
                S(1.158f,.294f,.141f,-.726f,.052f),S(1.24f,.32f,.158f,-.734f,.041f),
                S(1.297f,.287f,.13f,-.75f,.034f),S(1.314f,.18f,.098f,-.765f));
            // Inlaid woven headrest, embroidered club mark, charcoal seam and return.
            Loft(t,"Headrest insert",SeatWeave,.7f,S(1.14f,.112f,.034f,-.664f),
                S(1.16f,.187f,.045f,-.664f),S(1.231f,.201f,.049f,-.671f),
                S(1.273f,.16f,.042f,-.693f),S(1.284f,.089f,.027f,-.702f));
            for(int stripe=-1;stripe<=1;stripe++)
                Detail(t,"Embroidery",.024f*stripe,1.207f,-.642f,.016f,.043f,.004f,
                    stripe==-1 ? Webbing : Stitch,.001f,-7,18);
            for (int i=-1;i<=1;i+=2)
            {
                Cord(t,"Neck seam "+i,Leather,.0026f,new(i*.037f,1.145f,-.648f),
                    new(i*.089f,1.166f,-.653f),new(i*.100f,1.226f,-.66f),
                    new(i*.078f,1.269f,-.684f),new(i*.042f,1.282f,-.693f));
                Loft(t,"Hip wing",Suede,.81f,S(.326f,.086f,.483f,-.423f),
                    S(.379f,.115f,.601f,-.408f),S(.437f,.112f,.59f,-.401f),
                    S(.485f,.098f,.539f,-.404f),S(.53f,.071f,.372f,-.423f),
                    S(.566f,.045f,.17f,-.519f)).localPosition=Vector3.right*i*.242f;
                var wing=Loft(t,"Rib wing",Suede,.85f,S(.486f,.084f,.178f,-.455f),
                    S(.555f,.093f,.193f,-.446f),S(.684f,.097f,.194f,-.513f),
                    S(.82f,.089f,.178f,-.548f),S(.914f,.12f,.223f,-.565f),
                    S(.972f,.151f,.25f,-.566f),S(1.018f,.143f,.208f,-.58f),
                    S(1.073f,.079f,.12f,-.635f));
                wing.localPosition=Vector3.right*i*.229f;
                Cord(t,"Piping "+i,Webbing,.0065f,new(i*.26f,.465f,-.13f),new(i*.278f,.503f,-.191f),
                    new(i*.282f,.535f,-.33f),new(i*.269f,.564f,-.419f),new(i*.27f,.687f,-.477f),
                    new(i*.269f,.801f,-.528f),new(i*.296f,.935f,-.509f),new(i*.304f,.989f,-.529f),
                    new(i*.288f,1.032f,-.591f),new(i*.215f,1.109f,-.699f),
                    new(i*.163f,1.148f,-.754f));
                Cord(t,"Bolster welt "+i,Leather,.004f,new(i*.295f,.388f,-.232f),
                    new(i*.299f,.422f,-.328f),new(i*.298f,.435f,-.431f),
                    new(i*.292f,.451f,-.551f),new(i*.282f,.467f,-.586f));
                Cord(t,"Shoulder seam "+i,Leather,.005f,new(i*.274f,.624f,-.479f),
                    new(i*.278f,.705f,-.517f),new(i*.273f,.827f,-.548f),
                    new(i*.289f,.916f,-.565f),new(i*.304f,.977f,-.569f),
                    new(i*.295f,1.023f,-.598f),new(i*.266f,1.075f,-.647f));
                Detail(t,"Bracket",i*.267f,.295f,-.461f,.024f,.173f,.397f,Frame,.01f);
                foreach(float z in new[]{-.573f,-.34f})
                    Round(t,"Seat bolt",i*.283f,.313f,z,.032f,.012f,Alloy,0,90);
                // Wrap the upper strap over the shoulder guide and down to its lap adjuster.
                Detail(t,"Front eyelet",i*.111f,1.051f,-.669f,.104f,.065f,.032f,Frame,.015f,-14);
                Detail(t,"Belt aperture",i*.111f,1.051f,-.65f,.087f,.043f,.014f,Rubber,.006f,-14);
                Detail(t,"Shoulder loop",i*.111f,1.009f,-.592f,.052f,.16f,.013f,Webbing,.006f,-44);
                Detail(t,"Webbing",i*.116f,.73f,-.49f,.052f,.49f,.014f,Webbing,.006f,-12);
                Detail(t,"Shoulder pad",i*.116f,.839f,-.5f,.07f,.168f,.023f,Leather,.01f,-12);
                Detail(t,"Strap trim",i*.116f,.837f,-.486f,.046f,.011f,.004f,Webbing,.001f,-12);
                Detail(t,"Adjuster",i*.116f,.626f,-.459f,.066f,.056f,.015f,Frame,.006f,-12);
                Detail(t,"Adjuster bar",i*.116f,.625f,-.45f,.052f,.011f,.006f,Alloy,.002f,-12);
                Detail(t,"Lap strap",i*.116f,.498f,-.397f,.052f,.135f,.014f,Webbing,.006f,-73);
                Detail(t,"Tongue",i*.116f,.48f,-.313f,.045f,.011f,.051f,Alloy,.005f);
                Detail(t,"Tongue slot",i*.116f,.486f,-.305f,.025f,.003f,.012f,Rubber,.001f);
                Detail(t,"Harness port",i*.111f,1.051f,-.797f,.106f,.065f,.047f,Frame,.019f,-14);
                Detail(t,"Harness insert",i*.111f,1.051f,-.82f,.084f,.042f,.022f,Rubber,.01f,-14);
                Detail(t,"Belt",i*.111f,.78f,-.765f,.051f,.546f,.016f,Webbing,.006f,-13);
                Detail(t,"Buckle",i*.111f,.887f,-.794f,.071f,.074f,.023f,Rubber,.009f,-13);
                Detail(t,"Latch",i*.111f,.886f,-.807f,.046f,.023f,.012f,Alloy,.005f,-13);
                Cord(t,"Shell relief "+i,Frame,.009f,new(i*.141f,.421f,-.688f),
                    new(i*.172f,.782f,-.68f),new(i*.238f,.987f,-.677f),new(i*.169f,1.092f,-.771f));
            }
            for (int i=-1;i<=1;i++)
                Detail(t,"Logo",i*.044f,1.236f,-.864f,.027f,.074f,.013f,i==1 ? Trim : Stitch,.004f,-11,-22);
        }

        // Road-car recliner for the starter kit. The independent head pad and the
        // paired locking hinges distinguish it from the fixed-shell racing seat.
        void Recliner(Transform t)
        {
            Loft(t,"Seat pan",Leather,.47f,S(.262f,.41f,.475f,-.443f),
                S(.297f,.485f,.534f,-.444f),S(.361f,.512f,.551f,-.433f),
                S(.411f,.491f,.528f,-.429f),S(.421f,.412f,.488f,-.419f));
            Loft(t,"Woven centre",SeatWeave,.54f,S(.374f,.372f,.471f,-.41f),
                S(.41f,.393f,.528f,-.414f),S(.443f,.355f,.474f,-.408f),S(.448f,.302f,.419f,-.401f));
            Loft(t,"Reclining shell",Leather,.52f,S(.329f,.399f,.154f,-.619f),
                S(.431f,.497f,.182f,-.617f,.051f),S(.58f,.508f,.155f,-.649f,.054f),
                S(.722f,.462f,.149f,-.676f,.046f),S(.878f,.491f,.151f,-.709f,.039f),
                S(.952f,.488f,.147f,-.727f,.032f),S(1.022f,.436f,.135f,-.741f),
                S(1.044f,.334f,.108f,-.747f),S(1.05f,.201f,.082f,-.75f));
            Loft(t,"Recliner lumbar",SeatWeave,.64f,S(.412f,.315f,.09f,-.541f),
                S(.517f,.354f,.132f,-.557f),S(.588f,.349f,.117f,-.568f),
                S(.715f,.333f,.086f,-.603f),S(.884f,.342f,.104f,-.637f),
                S(.947f,.318f,.102f,-.65f),S(.973f,.237f,.074f,-.664f));
            Loft(t,"Neck pad",Leather,.55f,S(1.097f,.219f,.102f,-.754f),
                S(1.119f,.28f,.154f,-.756f),S(1.179f,.293f,.167f,-.761f),
                S(1.263f,.265f,.141f,-.77f),S(1.289f,.214f,.123f,-.774f),
                S(1.298f,.149f,.084f,-.774f));
            for(int side=-1;side<=1;side+=2)
            {
                float x=.071f*side;
                Round(t,"Headrest guide",x,1.078f,-.747f,.014f,.09f,Alloy,0);
                Round(t,"Guide collar",x,1.05f,-.747f,.035f,.019f,Rubber,0);
                var hip=Loft(t,"Hip roll",Suede,.78f,S(.344f,.093f,.427f,-.418f),
                    S(.405f,.114f,.474f,-.406f),S(.455f,.109f,.433f,-.429f),
                    S(.501f,.082f,.29f,-.49f),S(.515f,.057f,.151f,-.531f));
                hip.localPosition=Vector3.right*(.199f*side);
                var wing=Loft(t,"Recliner side",Suede,.71f,S(.418f,.079f,.146f,-.521f),
                    S(.51f,.116f,.166f,-.51f),S(.652f,.112f,.166f,-.543f),
                    S(.79f,.098f,.155f,-.583f),S(.907f,.107f,.151f,-.615f),
                    S(.963f,.081f,.093f,-.651f),S(1.005f,.04f,.064f,-.699f));
                wing.localPosition=Vector3.right*(.185f*side);
                Cord(t,"Recliner piping "+side,SeatWeave,.0035f,new(.22f*side,.5f,-.442f),
                    new(.22f*side,.65f,-.475f),new(.212f*side,.792f,-.515f),
                    new(.208f*side,.903f,-.545f),new(.197f*side,.968f,-.614f),
                    new(.182f*side,1.018f,-.693f));
                Cord(t,"Headrest seam "+side,Suede,.003f,new(.117f*side,1.11f,-.716f),
                    new(.133f*side,1.165f,-.696f),new(.125f*side,1.242f,-.72f),
                    new(.099f*side,1.282f,-.719f),new(.071f*side,1.297f,-.772f));
                Detail(t,"Hinge stay",.242f*side,.462f,-.619f,.026f,.225f,.08f,Frame,.012f,-9);
                Round(t,"Hinge",.257f*side,.384f,-.608f,.118f,.043f,Rubber,0,90);
                Round(t,"Recline adjuster",.284f*side,.384f,-.608f,.088f,.026f,Frame,0,90);
                Round(t,"Centre cap",.299f*side,.384f,-.608f,.054f,.008f,Shell,0,90);
                for(int j=0;j<10;j++)
                {
                    float a=Mathf.PI*j/5;
                    Round(t,"Dial ridge",.285f*side,.384f+.044f*Mathf.Sin(a),-.608f+.044f*Mathf.Cos(a),
                        .009f,.022f,Frame,0,90);
                }
            }
            for(int j=0;j<4;j++)
            {
                float y=.619f+j*.078f;
                Detail(t,"Seat tuck",0,y,-.518f-j*.02f,.313f,.005f,.006f,Suede,.002f,-14);
                Detail(t,"Seat tuck",0,.448f,-.472f+j*.073f,.322f,.004f,.005f,Suede,.002f);
            }
        }

        void GTInstrument(Transform w)
        {
            Detail(w,"Instrument recess",0,.032f,-.03f,.113f,.07f,.01f,Rubber,.005f);
            Detail(w,"LCD",0,.032f,-.036f,.102f,.056f,.005f,Dark,.002f);

            // A fixed D1 manufacturer mark, not simulated speed or gear data.
            // Trace the two contours of the D clockwise in millimetres, facing the driver.
            const string key="D1 face mark";
            if(!models.TryGetValue(key,out var mark))
            {
                var vertices=new Vector3[]{
                    new(-21,16,0),new(-4,16,0),new(3,9,0),new(3,-9,0),new(-4,-16,0),new(-21,-16,0),
                    new(-15,10,0),new(-6,10,0),new(-3,7,0),new(-3,-7,0),new(-6,-10,0),new(-15,-10,0),
                    new(8,9,0),new(15,16,0),new(21,16,0),new(21,-16,0),new(15,-16,0),new(15,9,0)
                };
                var uv=new Vector2[vertices.Length];
                for(int i=0;i<vertices.Length;i++)
                {
                    vertices[i].x+=vertices[i].y*.12f;
                    vertices[i]*=.001f;
                    uv[i]=vertices[i];
                }
                mark=new Mesh {name=key,vertices=vertices,uv=uv};
                mark.triangles=new[]{
                    0,1,6, 6,1,7, 1,2,7, 7,2,8, 2,3,8, 8,3,9,
                    3,4,9, 9,4,10, 4,5,10, 10,5,11, 5,0,11, 11,0,6,
                    12,13,17, 13,14,17, 17,14,15, 17,15,16
                };
                mark.RecalculateNormals();
                mark.RecalculateTangents();
                models.Add(key,mark);
            }
            Part(w,key,mark,Ice).localPosition=new Vector3(0,.032f,-.0394f);
            for(int side=-1;side<=1;side+=2)
            {
                for(int j=0;j<6;j++)
                {
                    float length=.018f-j*.002f;
                    Detail(w,"Level",side*(.046f-length*.5f),.0145f+j*.007f,-.039f,
                        length,.004f,.001f,j<3?Ice:j==3?Trim:Frame);
                }
                foreach(float y in new[]{.001f,.063f})
                    Round(w,"Bezel fastener",side*.052f,y,-.035f,.004f,.002f,Alloy);
            }
        }

        void GTWheel(Transform w)
        {
            // Closed thumb loops and a continuous faceplate, joining the two hand centres
            // used by the seated driver's IK. The grip and paddles turn with the shaft.
            Loft(w,"Butterfly chassis",Shell,.42f,S(-.091f,.109f,.025f,0),
                S(-.075f,.158f,.042f,0),S(-.026f,.222f,.044f,0),S(.052f,.243f,.043f,0),
                S(.076f,.227f,.038f,0),S(.083f,.144f,.036f,0));
            Loft(w,"GT front plate",Frame,.39f,S(-.084f,.11f,.006f,-.024f),
                S(-.069f,.151f,.007f,-.024f),S(-.02f,.212f,.007f,-.024f),
                S(.05f,.232f,.007f,-.024f),S(.072f,.219f,.007f,-.024f),
                S(.078f,.14f,.007f,-.024f));
            // Cast shoulders capture both loops, instead of ending a round tube on the face.
            for(int side=-1;side<=1;side+=2)
            {
                Detail(w,"Grip ferrule",side*.111f,.071f,0,.024f,.043f,.046f,Shell,.009f,0,side*5);
                Detail(w,"Ferrule band",side*.122f,.072f,0,.005f,.042f,.044f,Trim,.002f,0,side*5);
                Detail(w,"Return ferrule",side*.088f,-.081f,0,.025f,.035f,.038f,Shell,.007f,0,-side*19);
                Cord(w,"Grip reveal "+side,Leather,.0018f,new(side*.167f,-.085f,-.019f),
                    new(side*.167f,-.046f,-.017f),new(side*.167f,-.01f,-.022f),
                    new(side*.167f,.035f,-.03f),new(side*.167f,.067f,-.023f));
            }
            GTInstrument(w);
            for(int j=-7;j<=7;j++)
                Detail(w,"Shift light",j*.009f,.073f,-.029f,.0065f,.005f,.005f,
                    j<0?Ice:j<4?Trim:Rubber,.001f);
            for(int s=-1;s<=1;s+=2)
            {
                var grip=Loft(w,"Palm swell",Suede,.88f,S(-.104f,.025f,.024f,0),
                    S(-.094f,.042f,.037f,0),S(-.071f,.045f,.042f,0),S(-.032f,.039f,.043f,.003f),
                    S(.008f,.043f,.049f,0),S(.039f,.049f,.055f,-.003f),
                    S(.07f,.045f,.047f,0),S(.081f,.027f,.034f,0));
                grip.localPosition=Vector3.right*(s*.161f);
                Cord(w,"Upper grip "+s,Suede,.021f,new(.161f*s,.052f,0),
                    new(.15f*s,.069f,0),new(.13f*s,.075f,0),new(.108f*s,.072f,0));
                Cord(w,"Lower grip "+s,Suede,.017f,new(.161f*s,-.075f,0),
                    new(.153f*s,-.093f,0),new(.133f*s,-.099f,0),new(.081f*s,-.079f,0));
                Detail(w,"Paddle pivot",s*.077f,.012f,.027f,.069f,.032f,.038f,Rubber,.005f);
                Detail(w,"Shift paddle",s*.112f,.017f,.045f,.04f,.105f,.009f,Alloy,.004f,0,-s*11);
                Detail(w,"Clutch paddle",s*.089f,-.046f,.043f,.076f,.023f,.008f,Frame,.004f,0,s*12);
                for(int j=0;j<3;j++)
                {
                    float bx=(.071f+.018f*j)*s,by=.041f+.01f*(j%2);
                    Round(w,"Button well",bx,by,-.029f,.019f,.008f,Rubber);
                    Round(w,"Tactile switch",bx,by,-.035f,.014f,.01f,j==0?Trim:j==1?Stitch:Ice);
                }
                Round(w,"Hat switch",s*.083f,.005f,-.036f,.022f,.021f,Rubber);
                Round(w,"Hat cap",s*.083f,.005f,-.047f,.017f,.004f,Frame);
                for(int k=-1;k<=1;k+=2)
                {
                    Detail(w,"Hat detent",s*.083f+k*.005f,.005f,-.0495f,.004f,.002f,.0015f,Stitch);
                    Detail(w,"Hat detent",s*.083f,.005f+k*.005f,-.0495f,.002f,.004f,.0015f,Stitch);
                }
                Detail(w,"Thumb scroll",s*.107f,.009f,-.031f,.016f,.038f,.015f,Trim,.006f);
                for(int j=-2;j<=2;j++)
                    Detail(w,"Scroll ridge",s*.107f,.009f+.005f*j,-.039f,.013f,.002f,.002f,Rubber);
                Round(w,"Lock screw",s*.066f,-.052f,-.027f,.008f,.005f,Alloy);
            }
            for(int i=-1;i<=1;i++)
            {
                float x=i*.045f,y=i==0?-.05f:-.03f;
                Round(w,"Dial bezel",x,y,-.03f,.037f,.008f,i==0?Trim:Alloy);
                Round(w,"Encoder",x,y,-.041f,.029f,.017f,Rubber);
                for(int k=-4;k<=4;k++)
                {
                    float a=k*32*Mathf.Deg2Rad;
                    Detail(w,"Dial mark",x+.022f*Mathf.Sin(a),y+.022f*Mathf.Cos(a),-.028f,
                        .002f,.004f,.002f,Stitch,0,0,-32*k);
                }
                Detail(w,"Switch",x,y,-.052f,.011f,.027f,.009f,Frame,.003f,0,-i*32);
                Detail(w,"Index",x+i*.005f,y+.008f,-.057f,.004f,.007f,.003f,Stitch,.001f,0,-i*32);
            }
            Batch(w,"GT wheel");
        }

        void Wheel(Transform rig)
        {
            var boss=Group(rig,"Steering",new Vector3(0,.912f,-.061f));
            GTWheel(Group(boss,"GT rim",Vector3.zero));
            var w=Group(boss,"Round rim",Vector3.zero);
            Ring(w,0,0,0,.161f,Suede);
            Detail(w,"Index",0,.161f,0,.023f,.041f,.042f,Trim,.01f);
            Round(w,"Hub",0,0,-.008f,.126f,.036f,Shell);
            Round(w,"Lock ring",0,0,-.031f,.077f,.015f,Frame);
            Round(w,"Rotor",0,0,-.039f,.057f,.011f,Rubber);
            Round(w,"Selector",0,0,-.046f,.033f,.009f,Trim);
            for(int i=0;i<6;i++)
            {
                float a=i*Mathf.PI/3;
                Round(w,"Hex",.048f*Mathf.Sin(a),.048f*Mathf.Cos(a),-.029f,.009f,.009f,Alloy);
            }
            for (int i=-1;i<=1;i+=2)
            {
                Detail(w,"Thumb rest",i*.104f,.004f,0,.121f,.063f,.027f,Shell,.012f,0,i*9);
                Detail(w,"Spoke",i*.043f,-.091f,0,.031f,.141f,.017f,Frame,.007f,0,i*29);
                Detail(w,"Paddle",i*.11f,.028f,.049f,.045f,.126f,.013f,Alloy,.006f,0,-i*14);
                Detail(w,"Grip",i*.15f,.015f,0,.048f,.115f,.048f,Leather,.022f,0,i*7);
                for(int j=0;j<3;j++)
                    Round(w,"Switch",i*(.081f+j*.019f),.016f,-.017f,.015f,.011f,
                        j==1 ? Alloy : i==1 ? Accent : Ice);
                Round(w,"Encoder",i*.095f,-.013f,-.022f,.028f,.018f,Frame);
                Detail(w,"Pointer",i*.095f,-.007f,-.033f,.004f,.011f,.004f,Stitch);
            }
            // The two thumb cuts terminate in the rim, with hand stitching along the inside arc.
            for(int side=-1;side<=1;side+=2)
            {
                var welt=new Vector3[25];
                for(int i=0;i<welt.Length;i++)
                {
                    float angle=.28f+i*.106f;
                    welt[i]=new Vector3(side*.149f*Mathf.Sin(angle),.149f*Mathf.Cos(angle),-.0145f);
                }
                Cord(w,"Inside seam "+side,Leather,.0019f,welt);
                Round(w,"Thumb bolt",side*.071f,-.011f,-.015f,.009f,.004f,Alloy);
                Round(w,"Thumb socket",side*.071f,-.011f,-.0173f,.005f,.001f,Rubber);
            }
            Batch(w,"Wheel");
        }
    }
}
