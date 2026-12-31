using UnityEngine;

namespace Club
{
    public sealed partial class ClubRoom
    {
        Transform counterMug, brewer, cups;
        GameObject readyLamp, refillLamp, reserveCoffee;
        Collider coffeeHit;
        internal Collider CoffeeTarget => coffeeHit;
        int displayedStock=-1;

        internal void ShowCoffee(bool installed,int stock)
        {
            int count=installed?Mathf.Clamp(stock,0,24):-1;
            if(count==displayedStock) return;
            if(!brewer) BuildBrewer();
            displayedStock=count;
            counterMug.gameObject.SetActive(!installed);
            brewer.gameObject.SetActive(installed);
            coffeeHit.enabled=installed;
            reserveCoffee.SetActive(count>12);
            if(!installed) return;
            cups.gameObject.SetActive(count>0);
            cups.localPosition=new Vector3(.117f,.454f+(count-1)*.006f,-.066f);
            readyLamp.SetActive(count>0);
            refillLamp.SetActive(count==0);
        }

        // The left upright is common to both drives and opposite the T1 bracket.
        internal void FitCupHolder(int index)
        {
            var rig=Mount(index);
            if(rig.Find("Drink holder")) return;
            var mount=Group(rig,"Drink holder",new Vector3(-.414f,.672f,.22f));
            Detail(mount,"Clamp",.078f,.009f,.036f,.02f,.092f,.056f,Frame,.004f,-9);
            Detail(mount,"Support",.039f,-.011f,.017f,.087f,.013f,.063f,Frame,.004f);
            Round(mount,"Base",0,-.006f,0,.104f,.014f,Frame,0);
            Round(mount,"Liner",0,.002f,0,.091f,.004f,Rubber,0);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Detail(mount,"Guide",sign*.047f,.022f,0,.008f,.051f,.018f,Frame,.002f);
                Round(mount,"Bolt",.066f,sign*.026f+.01f,.036f,.012f,.006f,Alloy,0,90);
            }
            Ring(mount,0,.047f,0,.047f,Rubber);
            mount.Find("Ring").localRotation=Quaternion.Euler(90,0,0);
            Batch(mount,"Coffee bracket");
            var cup=Group(mount,"Takeaway",new Vector3(0,.004f,0));
            Loft(cup,"Tapered paper","F2E4CB",1,S(0,.061f,.061f),S(.111f,.088f,.088f));
            Loft(cup,"Kraft sleeve","BA8051",1,S(.042f,.074f,.074f),S(.084f,.085f,.085f));
            Round(cup,"Rim",0,.112f,0,.094f,.008f,Dark,0);
            Round(cup,"Lid",0,.119f,0,.087f,.01f,Dark,0);
            Detail(cup,"Sip slot",-.032f,.124f,0,.006f,.002f,.015f,Rubber,.002f);
            Batch(cup,"Takeaway coffee");
            cup.gameObject.SetActive(false);
        }

        internal void PlaceDrink(int index,bool served)
        {
            var cup=Mount(index).Find("Drink holder/Takeaway");
            if(cup) cup.gameObject.SetActive(served);
        }

        void BuildBrewer()
        {
            var t=brewer=Group(root,"Coffee station",new Vector3(-3.46f,.88f,-.61f));
            var hit=t.gameObject.AddComponent<BoxCollider>();
            hit.center=new Vector3(0,.283f,0);
            hit.size=new Vector3(.396f,.566f,.462f);
            coffeeHit=hit;
            Detail(t,"Foot",0,.008f,0,.368f,.016f,.421f,Rubber,.007f);
            Detail(t,"Plinth",0,.03f,0,.396f,.04f,.462f,Dark,.014f);
            Detail(t,"Boiler",0,.239f,.083f,.388f,.41f,.287f,Enamel,.022f);
            Detail(t,"Recess",0,.175f,-.064f,.347f,.25f,.017f,Dark,.008f);
            foreach(int s in new[]{-1,1})
            {
                Detail(t,"Side cheek",s*.176f,.173f,-.105f,.036f,.267f,.162f,Enamel,.012f);
                for(int j=0;j<12;j++)
                    Detail(t,"Heat vent",s*.194f,.114f+j*.01f,.118f,.002f,.005f,.125f,Rubber);
                Round(t,"Service screw",s*.139f,.26f,-.073f,.009f,.004f,Alloy);
            }
            Detail(t,"Drain well",0,.05f,-.152f,.312f,.014f,.147f,Rubber,.006f);
            for(int i=-14;i<=14;i++)
                Detail(t,"Drip grille",i*.0105f,.058f,-.152f,.006f,.005f,.135f,Alloy,.002f);
            Detail(t,"Tray pull",0,.031f,-.231f,.302f,.022f,.008f,Alloy,.004f);
            Detail(t,"Fascia",0,.368f,-.109f,.394f,.15f,.216f,Enamel,.019f);
            Detail(t,"Bezel",0,.368f,-.215f,.357f,.114f,.018f,Alloy,.008f);
            Detail(t,"Control glass",0,.368f,-.223f,.348f,.104f,.012f,Glaze,.005f);
            Detail(t,"Downlight",0,.292f,-.194f,.245f,.005f,.012f,Warm);
            Detail(t,"Brew group",0,.275f,-.137f,.127f,.06f,.094f,Dark,.014f);
            Detail(t,"Chrome face",0,.269f,-.185f,.122f,.045f,.008f,Alloy,.004f);
            foreach(int side in new[]{-1,1})
            {
                Round(t,"Spout collar",side*.022f,.242f,-.151f,.029f,.02f,Dark,0);
                Round(t,"Espresso spout",side*.022f,.226f,-.151f,.019f,.03f,Alloy,0);
                Round(t,"Bore",side*.022f,.211f,-.151f,.012f,.002f,Rubber,0);
                Round(t,"Dose dial",side*.122f,.368f,-.232f,.064f,.014f,Alloy);
                Round(t,"Dial inset",side*.122f,.368f,-.24f,.052f,.006f,Dark);
                Detail(t,"Index",side*.122f,.387f,-.244f,.003f,.011f,.002f,Stitch);
            }
            // Lit cup pictogram. The neighbouring check changes to a cross when empty.
            Detail(t,"Saucer",-.032f,.343f,-.23f,.064f,.005f,.002f,Opal);
            Detail(t,"Cup",-.032f,.364f,-.23f,.047f,.028f,.002f,Opal);
            Ring(t,-.006f,.368f,-.231f,.011f,Opal);
            for(int j=-1;j<=1;j++)
                Detail(t,"Steam",-.032f+j*.012f,.39f,-.23f,.004f,.014f,.002f,Opal,0,0,-17);

            // Clear hopper, dark roast beneath two staggered rows of visible beans.
            const string roast="482B21";
            Round(t,"Hopper collar",-.059f,.45f,-.042f,.19f,.019f,Frame,0);
            Round(t,"Hopper",-.059f,.512f,-.042f,.174f,.113f,Glazing,0);
            Round(t,"Roast",-.059f,.488f,-.042f,.152f,.064f,roast,0);
            for(int j=0;j<2;j++)
            for(int i=0;i<28;i++)
            {
                float a=(i+j*.5f)*Mathf.PI/14;
                Detail(t,"Bean",-.059f+.077f*Mathf.Sin(a),.514f+j*.009f+.003f*Mathf.Cos(5*a),
                    -.042f+.077f*Mathf.Cos(a),.015f,.01f,.009f,i%3==0?"70422C":roast,.004f,0,
                    24*Mathf.Sin(4*a),a*Mathf.Rad2Deg);
            }
            Round(t,"Hopper lid",-.059f,.57f,-.042f,.182f,.014f,Dark,0);
            Round(t,"Finger grip",-.059f,.58f,-.042f,.055f,.012f,Alloy,0);
            Round(t,"Cup sleeve",.117f,.445f,-.066f,.111f,.014f,Dark,0);
            Batch(t,"Brewer");

            // Sealed reserve pouch on the free 18 cm of worktop left of the boiler.
            var bag=Group(t,"Reserve coffee",new Vector3(-.29f,0,-.266f));
            reserveCoffee=bag.gameObject;
            bag.localRotation=Quaternion.Euler(0,-14,0);
            const string kraft="BA8051", paper="F2E4CB";
            Loft(bag,"Gusseted beans",kraft,.32f,
                S(0,.098f,.066f),S(.013f,.108f,.076f),S(.123f,.108f,.076f),
                S(.146f,.104f,.066f),S(.175f,.116f,.012f),S(.18f,.118f,.004f));
            Detail(bag,"Heat seal",0,.185f,0,.118f,.012f,.005f,kraft,.002f);
            Detail(bag,"Fold",0,.177f,-.005f,.116f,.003f,.004f,roast);
            Round(bag,"One-way valve",0,.131f,-.036f,.016f,.006f,roast);
            Detail(bag,"Roaster label",0,.073f,-.038f,.071f,.074f,.002f,paper);
            Detail(bag,"Roast stripe",0,.046f,-.0395f,.071f,.012f,.001f,roast);
            Detail(bag,"Coffee bean",0,.087f,-.04f,.022f,.033f,.003f,roast,.001f,0,-27);
            Detail(bag,"Crease",0,.087f,-.042f,.002f,.034f,.001f,paper,0,0,-27);
            Batch(bag,"Sealed beans");
            var contact=new Contacts();
            contact.Patch(0,.0014f,0,.102f,.072f,.012f,.02f,.67f);
            PlaceContacts(bag,"Pouch contact",contact);

            cups=Group(t,"Paper cups",Vector3.zero);
            // Nested cups sink into an opaque sleeve. One additional rim per serving.
            Loft(cups,"Inverted cup",Stitch,1,S(0,.087f,.087f),S(.091f,.059f,.059f),S(.095f,.059f,.059f));
            Round(cups,"Nested walls",0,-.069f,0,.086f,.138f,Stitch,0);
            for(int i=0;i<24;i++)
                Round(cups,"Rolled rim",0,-i*.006f,0,.092f,.0045f,Stitch,0);
            Round(cups,"Insulating band",0,.045f,0,.079f,.033f,"AE7646",0);
            Batch(cups,"Cup stack");

            var ready=Group(t,"Ready",Vector3.zero);
            Detail(ready,"Tick",.037f,.36f,-.231f,.024f,.009f,.003f,Ice,0,0,-43);
            Detail(ready,"Tick",.058f,.368f,-.231f,.048f,.009f,.003f,Ice,0,0,53);
            readyLamp=ready.gameObject;
            var empty=Group(t,"Refill",Vector3.zero);
            for(int s=-1;s<=1;s+=2)
                Detail(empty,"Cross",.05f,.368f,-.231f,.053f,.009f,.003f,Accent,0,0,45*s);
            refillLamp=empty.gameObject;
            var shade=new Contacts();
            shade.Patch(0,.0014f,0,.365f,.42f,.016f,.064f,.75f);
            PlaceContacts(t,"Brewer contact",shade);
        }
    }
}
