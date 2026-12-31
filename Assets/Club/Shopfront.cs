using UnityEngine;
using UnityEngine.Rendering;

namespace Club
{
    public sealed partial class ClubRoom
    {
        const string Glazing="8BAFBE";
        const float WestPassage=-10.9f, EastPassage=.73f;

        void Shopfront()
        {
            var glass=Paint(Glazing);
            glass.SetOverrideTag("RenderType","Transparent");
            glass.SetFloat("_Surface",1);
            glass.SetFloat("_SrcBlend",(float)BlendMode.One);
            glass.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_ZWrite",0);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            // Keep reflected room geometry without hard pinpoints from the fill lights.
            glass.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            glass.SetFloat("_SpecularHighlights",0);
            glass.SetFloat("_Smoothness",.91f);
            var tint=glass.color;
            tint.a=.105f;
            glass.color=tint;
            glass.renderQueue=(int)RenderQueue.Transparent;
            foreach(string pass in new[]{"ShadowCaster","DepthOnly","DepthNormals"}) glass.SetShaderPassEnabled(pass,false);

            Detail(root,"Lintel",-1.56f,2.58f,-2.6f,4.88f,.84f,.2f,Wall);
            Detail(root,"Door pocket",.16f,1.08f,-2.6f,1.44f,2.16f,.2f,Wall);
            Detail(root,"Spandrel",-2.82f,.191f,-2.6f,2.36f,.382f,.2f,Counter);
            Detail(root,"Baseboard",-2.82f,.068f,-2.479f,2.36f,.136f,.042f,Frame,.005f);
            Detail(root,"Sill",-2.82f,.396f,-2.517f,2.36f,.045f,.357f,Oak,.009f);
            foreach(float x in new[]{-3.946f,-3.224f,-1.722f})
            {
                Detail(root,"Mullion",x,1.294f,-2.55f,.063f,1.75f,.14f,Dark,.006f);
                Detail(root,"Pressure cap",x,1.294f,-2.476f,.05f,1.75f,.012f,Frame,.003f);
            }
            foreach(float y in new[]{.446f,2.134f})
                Detail(root,"Transom",-2.82f,y,-2.55f,2.36f,.057f,.115f,Dark,.004f);
            Detail(root,"Shop window",-2.477f,1.29f,-2.552f,1.506f,1.678f,.01f,Glazing);
            plainPane=Group(root,"West bay",new Vector3(HatchX,1.29f,-2.552f));
            Detail(plainPane,"West pane",0,0,0,.664f,1.678f,.01f,Glazing);
            Detail(root,"Window pelmet",-2.832f,2.279f,-2.439f,2.326f,.086f,.163f,Dark,.005f);
            Detail(root,"Linear diffuser",-2.832f,2.233f,-2.393f,2.273f,.012f,.026f,Warm);

            var pavement=Group(root,"Forecourt",Vector3.zero);
            Detail(pavement,"Brick pier",-.343f,1.36f,-3.068f,.33f,2.72f,.79f,Brick);
            Detail(pavement,"Plinth",-.343f,.124f,-3.068f,.36f,.248f,.81f,Frame,.008f);
            Detail(pavement,"Return",-4.17f,1.4f,-3.098f,.34f,2.8f,1.17f,Brick);
            Detail(pavement,"Canopy",-1.99f,2.662f,-3.444f,6.45f,.165f,1.725f,Dark,.012f);
            Detail(pavement,"Drip edge",-1.99f,2.582f,-4.305f,6.45f,.062f,.061f,Frame,.006f);
            for(int i=0;i<9;i++)
                Detail(pavement,"Cedar soffit",-1.99f,2.558f,-2.747f-.177f*i,6.37f,.04f,.169f,Counter,.005f);
            foreach(float x in new[]{-1.14f,-3.41f})
            {
                Round(pavement,"Recess",x,2.532f,-3.32f,.156f,.025f,Dark,0);
                Round(pavement,"Downlight",x,2.517f,-3.32f,.115f,.008f,Warm,0);
            }
            // Staggered 900 x 600 mm granite slabs meet the projected bicycle lane.
            Detail(pavement,"Subgrade",-2,-.086f,-4.158f,19,.116f,3.32f,Dark);
            for(int row=0;row<5;row++)
                for(int i=-11;i<=10;i++)
                    Detail(pavement,"Paver",-2+.9f*i+.45f*(row%2),-.021f,-2.80f-.6f*row,
                        .895f,.037f,.595f,Tile,.003f);
            Detail(pavement,"Mat surround",-1.1f,.001f,-3.34f,1.352f,.007f,1.51f,Rubber);
            Detail(pavement,"Entrance mat",-1.1f,.005f,-3.34f,1.31f,.007f,1.47f,Felt);
            Detail(pavement,"Drain",-2,-.005f,-5.545f,19,.007f,.086f,Frame);
            Detail(pavement,"Slot",-2,-.001f,-5.545f,19,.004f,.026f,Dark);
            Detail(pavement,"Kerb",-2,-.028f,-5.704f,19,.05f,.228f,Tile,.006f);
            var shadows=new Contacts();
            for(int i=-2;i<=2;i++)
            {
                float x=-3.06f+i*3.37f;
                shadows.Patch(x,-.001f,-5.63f,.167f,.167f,.083f,.11f,.73f);
                Round(pavement,"Post base",x,.026f,-5.63f,.167f,.056f,Dark,0);
                Round(pavement,"Bollard",x,.433f,-5.63f,.096f,.871f,Frame,0);
                Round(pavement,"Reflector",x,.74f,-5.63f,.099f,.046f,"DCAC54",0);
                Round(pavement,"Cap",x,.865f,-5.63f,.102f,.027f,Dark,0);
            }
            WalkableFrontage(pavement);
            CycleWindow(pavement,shadows);
            Batch(pavement,"Paving");
            PlaceContacts(pavement,"Kerb contacts",shadows);
            CityBike(pavement);
            Avenue(pavement);
            Spot("Canopy key",new Vector3(-1.14f,2.48f,-3.32f),new Vector3(-.83f,0,-3.95f),"FFE5C8",4.5f,112,true);
            // Place the fill behind the glass, under the pelmet. A light in front
            // of both panes produced a white hotspot next to the open hatch.
            Spot("Window fill",new Vector3(-2.89f,2.17f,-2.394f),new Vector3(-2.8f,.72f,-.86f),"C6DCFF",2.65f,112,false);
            Spot("Twilight",new Vector3(-3.52f,3.52f,-6.78f),new Vector3(-3.34f,.18f,-4.75f),"BDD7FF",13.2f,123,true);
            Spot("Porch bounce",new Vector3(-1.43f,2.165f,-2.19f),new Vector3(-1.1f,1.12f,-3.42f),"F8E8DB",1.72f,110,false);
        }

        void WalkableFrontage(Transform t)
        {
            // One continuous tread, flush with the club. The paver seams and drain
            // stay visual only, so a sideways step cannot snag on the threshold.
            void Solid(string label,float x,float y,float z,float w,float h,float d)
            {
                var shape=Group(t,label,new Vector3(x,y,z)).gameObject.AddComponent<BoxCollider>();
                shape.size=new Vector3(w,h,d);
            }
            const float mid=(WestPassage+EastPassage)/2, span=EastPassage-WestPassage;
            Solid("Forecourt floor",mid,-.1f,-4.15f,span+.15f,.2f,3.3f);
            Solid("Pier",-.343f,1.36f,-3.068f,.36f,2.72f,.81f);
            Solid("Shop return",-4.17f,1.4f,-3.098f,.34f,2.8f,1.17f);
            Solid("Cycle rack",-4.038f,.52f,-4.975f,1.77f,1.04f,.64f);

            // Continue the facade past the previously hidden edge of the room.
            Detail(t,"Upper storey",-2.1f,7.5f,-2.57f,19,9,.27f,Brick);
            Detail(t,"Cornice",-2.1f,3.04f,-2.712f,19,.12f,.125f,Frame);
            Detail(t,"Neighbour",-5.78f,1.5f,-2.605f,3.54f,3,.205f,Brick);
            Solid("Neighbour wall",-5.78f,1.5f,-2.605f,3.54f,3,.205f);
            Solid("Cycle shop window",-9.22f,1.5f,-2.605f,3.34f,3,.205f);
            Solid("Bench seat",-5.99f,.223f,-3.004f,1.68f,.446f,.55f);
            Solid("Bench back",-5.99f,.643f,-2.805f,1.68f,.394f,.12f);
            // Both passage doors stand behind the ends of the customer route.
            foreach(float x in new[]{WestPassage,EastPassage})
            {
                Solid("Passage end",x,1.51f,-4.09f,.15f,3.02f,3.26f);
                Detail(t,"Passage",x,1.51f,-4.09f,.15f,3.02f,3.26f,Brick);
                float face=x+(x<0 ? .08f : -.08f);
                Detail(t,"Door surround",face,1.12f,-3.78f,.043f,2.24f,1.38f,Frame,.009f);
                Detail(t,"Passage doors",face,1.086f,-3.78f,.054f,2.172f,1.26f,Dark,.006f);
                foreach(float side in new[]{-1,1})
                    Detail(t,"Push bar",face,1.012f,-3.78f+side*.31f,.092f,.051f,.52f,Alloy,.006f);
                Detail(t,"Bulkhead",face,2.365f,-3.78f,.14f,.089f,.55f,Warm,.018f);
            }
            Solid("Kerb railing",mid,.437f,-5.63f,span,.874f,.102f);
            foreach(float y in new[]{.35f,.59f,.832f})
                Round(t,"Guard rail",mid,y,-5.63f,y>.8f ? .048f : .026f,span,Frame,0,90);

            // A left-facing information marker over the near end of reception.
            const float cx=-2.18f;
            Detail(t,"Desk sign",cx,2.315f,-.31f,.54f,.265f,.047f,Dark,.012f);
            foreach(float x in new[]{cx-.187f,cx+.187f})
                Detail(t,"Hanger",x,2.72f,-.31f,.012f,.56f,.012f,Frame);
            Round(t,"Info dot",cx+.136f,2.379f,-.339f,.034f,.013f,Opal);
            Detail(t,"Info stem",cx+.136f,2.289f,-.339f,.03f,.096f,.013f,Opal);
            Detail(t,"Desk arrow",cx-.062f,2.315f,-.339f,.21f,.024f,.013f,Trim);
            for(int side=-1;side<=1;side+=2)
                Detail(t,"Desk arrow",cx-.136f,2.315f+side*.032f,-.339f,.11f,.024f,.013f,Trim,0,0,side*42);
        }

        // Low seating leaves a clear line from the mat to the west passage.
        // Keep the seat and the new shop fittings in the existing paving batches.
        void CycleWindow(Transform t,Contacts shade)
        {
            const float seat=-5.99f;
            for(int i=0;i<5;i++)
                Detail(t,"Seat slat",seat,.426f,-3.226f+.102f*i,1.68f,.042f,.094f,Oak,.006f);
            for(int i=0;i<3;i++)
                Detail(t,"Back slat",seat,.555f+.112f*i,-2.838f+.021f*i,1.68f,.099f,.04f,Oak,.005f,11);
            foreach(float x in new[]{seat-.63f,seat+.63f})
            {
                Detail(t,"Seat runner",x,.377f,-3.015f,.06f,.058f,.506f,Frame,.006f);
                Detail(t,"Rear leg",x,.414f,-2.845f,.06f,.84f,.046f,Frame,.005f,11);
                Detail(t,"Front leg",x,.18f,-3.209f,.06f,.36f,.046f,Frame,.005f,-8);
                foreach(float z in new[]{-2.925f,-3.234f})
                {
                    Detail(t,"Shoe",x,.011f,z,.094f,.025f,.082f,Dark,.004f);
                    shade.Patch(x,-.001f,z,.094f,.082f,.01f,.1f,.8f);
                }
            }
            shade.Patch(seat,-.001f,-3,1.59f,.46f,.08f,.19f,.46f);

            // A recessed display case behind the glass. The backlit panel gives the
            // frame a legible silhouette at dusk without another realtime light.
            const float cx=-9.22f;
            const string linen="E3D3B8";
            var panel=Paint(linen);
            panel.EnableKeyword("_EMISSION");
            panel.SetColor("_EmissionColor",panel.color.linear*.39f);
            Detail(t,"Shop fascia",cx,2.66f,-2.22f,3.34f,.68f,1.1f,Brick);
            Detail(t,"Stall riser",cx,.29f,-2.2f,3.34f,.58f,1.02f,Counter);
            Detail(t,"Display deck",cx,.603f,-2.18f,3.34f,.046f,1.14f,Oak,.006f);
            Detail(t,"Light box",cx,1.47f,-1.675f,3.34f,1.73f,.078f,linen);
            Detail(t,"Transom strip",cx,2.299f,-2.399f,2.79f,.045f,.055f,Warm);
            Detail(t,"Store glass",cx,1.47f,-2.681f,2.89f,1.71f,.012f,Glazing);
            foreach(float sign in new[]{-1f,1f})
            {
                Detail(t,"Shop jamb",cx+sign*1.555f,1.46f,-2.19f,.23f,1.76f,1.04f,Brick);
                Detail(t,"Upright",cx+sign*1.422f,1.47f,-2.688f,.056f,1.73f,.112f,Dark,.004f);
                Detail(t,"Rail",cx,1.47f+sign*.823f,-2.688f,2.84f,.056f,.1f,Frame,.004f);
            }
            // Keep a diffuse backing behind the bike, with the mechanic's tools
            // on a real rail in front of it. All fittings share the paving batch.
            const float railZ=-1.784f;
            Detail(t,"Tool strip",cx,1.995f,railZ,2.92f,.059f,.04f,Frame,.004f);
            foreach(float x in new[]{cx-1.29f,cx+.07f,cx+1.29f})
                Detail(t,"Strip bracket",x,1.995f,railZ+.045f,.054f,.128f,.07f,Alloy,.003f);
            // Ring spanners hang in ascending sizes from their box ends.
            for(int i=0;i<6;i++)
            {
                float x=cx+.24f+i*.106f, reach=.161f+i*.032f;
                Round(t,"Hook",x,1.994f,railZ-.041f,.019f,.078f,Alloy);
                Ring(t,x,1.992f,railZ-.052f,.019f,Alloy);
                Detail(t,"Spanner",x,1.973f-reach*.5f,railZ-.052f,.016f,reach,.01f,Alloy,.004f);
                for(int side=-1;side<=1;side+=2)
                    Detail(t,"Jaw",x+side*.014f,1.96f-reach,railZ-.052f,.013f,.044f,.011f,Alloy,.003f,0,0,side*28);
            }
            float tyre=cx-1.04f;
            Round(t,"Tyre peg",tyre,1.994f,railZ-.095f,.044f,.21f,Oak);
            foreach(float dz in new[]{.078f,.159f})
                Ring(t,tyre,1.732f,railZ-dz,.32f,Rubber);
            Detail(t,"Spares shelf",cx-.237f,1.755f,-1.86f,.578f,.028f,.28f,Oak,.005f);
            for(int i=0;i<4;i++)
            {
                float x=cx-.437f+i*.118f;
                Round(t,"Lubricant",x,1.845f,-1.91f,.073f,.151f,Dark,0);
                Round(t,"Paper label",x,1.84f,-1.91f,.074f,.067f,i<2 ? Trim : Porcelain,0);
                Round(t,"Cap",x,1.944f,-1.91f,.031f,.05f,Alloy,0);
            }
            // A wheel truing stand on the service end of the bench.
            float hub=cx+1.024f;
            Detail(t,"Truing base",hub,.652f,-2.15f,.33f,.052f,.33f,Dark,.012f);
            foreach(float z in new[]{-2.26f,-2.04f})
                Detail(t,"Truing fork",hub,.91f,z,.05f,.464f,.034f,Frame,.005f);
            Ring(t,hub,1.104f,-2.15f,.308f,Rubber);
            Round(t,"Spindle",hub,1.104f,-2.15f,.055f,.293f,Alloy);
            for(int i=0;i<12;i++)
                Detail(t,"Spoke",hub,1.104f,-2.15f,.003f,.59f,.003f,Frame,0,0,15*i);
        }

        // Only the narrow west bay opens. Keep the facade's solid wall and add a
        // separate, non-blocking ray target on the indoor side of that wall.
        const float HatchX=-3.585f;
        internal static readonly Vector3 WindowAim=new Vector3(HatchX,1.29f,-2.45f);
        internal Collider WindowTarget {get; private set;}
        Transform plainPane,hatch,sash,windowCup;
        DriverPose windowBuyer;
        bool hatchOpen,windowPending,departing,carrying;
        float hatchSlide,walked,waited,pickup;
        int buyerStyle;

        void BuildWindow()
        {
            hatch=Group(root,"Coffee hatch",new Vector3(HatchX,0,-2.552f));
            var hit=hatch.gameObject.AddComponent<BoxCollider>();
            hit.center=new Vector3(0,1.42f,.098f);
            hit.size=new Vector3(.641f,.942f,.078f);
            hit.isTrigger=true;
            WindowTarget=hit;

            Detail(hatch,"Lower light",0,.72f,0,.664f,.544f,.01f,Glazing);
            Detail(hatch,"Shelf",0,1.004f,-.016f,.704f,.046f,.49f,Oak,.007f);
            Detail(hatch,"Service mat",-.05f,1.03f,-.139f,.38f,.006f,.21f,Rubber,.003f);
            Detail(hatch,"Slide track",.346f,1.05f,-.093f,1.36f,.045f,.038f,Dark,.004f);
            foreach(float x in new[]{-.251f,.251f})
            {
                Detail(hatch,"Support",x,.89f,.123f,.032f,.231f,.022f,Frame,.004f);
                Detail(hatch,"Brace",x,.888f,.171f,.026f,.2f,.019f,Frame,.003f,31);
                Round(hatch,"Fixing",x,.797f,.136f,.013f,.009f,Alloy);
            }
            // Nested paper cups stay indoors, clear of the moving pane.
            Loft(hatch,"Hatch stack","F2E4CB",1,S(1.027f,.064f,.064f),S(1.18f,.093f,.093f))
                .localPosition=new Vector3(.218f,0,.129f);
            for(int i=0;i<6;i++)
                Round(hatch,"Rim",.218f,1.137f+i*.009f,.129f,.095f,.005f,Porcelain,0);
            Detail(hatch,"Hatch light housing",0,2.095f,-.158f,.56f,.041f,.098f,Dark,.007f);
            Detail(hatch,"Hatch diffuser",0,2.072f,-.158f,.51f,.011f,.064f,Warm,.004f);
            Batch(hatch,"Coffee hatch");

            // Limit the throw to the customer and the ledge, away from the
            // showroom lights and without another realtime shadow allocation.
            Spot("Counter downlight",new Vector3(HatchX+.16f,2.045f,-2.69f),
                new Vector3(HatchX,1.42f,-3.22f),"FFE1BB",1.68f,89,false,hatch);
            hatch.Find("Counter downlight").GetComponent<Light>().range=1.48f;

            sash=Group(hatch,"Coffee sash",Vector3.zero);
            Detail(sash,"Sliding glass",0,1.587f,-.093f,.658f,1.03f,.01f,Glazing);
            foreach(int side in new[]{-1,1})
                Detail(sash,"Stile",side*.319f,1.587f,-.093f,.029f,1.04f,.025f,Frame,.004f);
            Detail(sash,"Bottom rail",0,1.088f,-.093f,.655f,.034f,.026f,Dark,.004f);
            Detail(sash,"Latch",-.307f,1.245f,-.069f,.043f,.155f,.03f,Alloy,.005f);
            Batch(sash,"Coffee sash");
        }

        internal void RefreshWindow(bool installed,bool open,bool pending,int style)
        {
            if(!installed)
            {
                ShowBarista(false,false,-1);
                if(hatch && hatch.gameObject.activeSelf)
                {
                    hatch.gameObject.SetActive(false);
                    plainPane.gameObject.SetActive(true);
                    hatchSlide=0;
                    sash.localPosition=Vector3.zero;
                    hatchOpen=windowPending=false;
                    RemoveWindowBuyer();
                }
                return;
            }
            if(!hatch) BuildWindow();
            if(!hatch.gameObject.activeSelf) hatch.gameObject.SetActive(true);
            if(plainPane.gameObject.activeSelf) plainPane.gameObject.SetActive(false);
            hatchOpen=open;
            windowPending=open && pending;
            buyerStyle=Mathf.Abs(style%3);
            if(!windowPending && windowBuyer) departing=true;
        }

        void RemoveWindowBuyer()
        {
            if(windowBuyer)
            {
                windowBuyer.gameObject.SetActive(false);
                Object.Destroy(windowBuyer.gameObject);
                windowBuyer=null;
            }
            walked=waited=pickup=0;
            carrying=departing=false;
        }

        // Walk between the rack and the projecting brickwork, turn a quarter
        // circle around the corner, then approach the ledge facing the player.
        const float StartX=-10.51f, LaneZ=-4.15f, BendRadius=.43f;
        const float WindowRun=HatchX-BendRadius-StartX, WindowCurve=BendRadius*Mathf.PI*.5f;
        const float WalkLength=WindowRun+WindowCurve+.55f;
        internal bool WindowReady => windowPending && !departing && windowBuyer && walked>=WalkLength && hatchSlide>=1;

        void TickWindow(float dt)
        {
            if(!hatch || !hatch.gameObject.activeSelf) return;
            hatchSlide=Mathf.MoveTowards(hatchSlide,hatchOpen?1:0,dt*1.6f);
            sash.localPosition=Vector3.right*Mathf.SmoothStep(0,.692f,hatchSlide);
            if(!windowBuyer)
            {
                if(!windowPending) return;
                var actor=Customer(new Vector3(StartX,0,LaneZ),buyerStyle);
                actor.name="Window customer";
                actor.localRotation=Quaternion.LookRotation(Vector3.right);
                windowBuyer=actor.GetComponent<DriverPose>();
                var shade=new Contacts();
                shade.Patch(0,.005f,0,.291f,.45f,.13f,.21f,.52f);
                PlaceContacts(actor,"Pedestrian shadow",shade);
            }

            var body=windowBuyer.transform;
            if(carrying) pickup=Mathf.Min(1,pickup+dt*1.4f);
            if(walked>=WalkLength && (!departing || (carrying && pickup<1)))
                windowBuyer.OnStandby(waited+=dt);
            else
            {
                float angle=Mathf.Clamp(walked-WindowRun,0,WindowCurve)/BendRadius;
                var forward=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var heading=Quaternion.LookRotation(departing?-forward:forward);
                body.localRotation=Quaternion.RotateTowards(body.localRotation,heading,dt*265);
                float step=1.31f*dt;
                if(Quaternion.Angle(body.localRotation,heading)>5) step=0;
                float next=Mathf.MoveTowards(walked,departing?0:WalkLength,step);
                if(departing && next<=0) { RemoveWindowBuyer(); return; }
                windowBuyer.Stride(Mathf.Abs(next-walked));
                walked=next;
                angle=Mathf.Clamp(walked-WindowRun,0,WindowCurve)/BendRadius;
                body.localPosition=new Vector3(StartX+Mathf.Min(walked,WindowRun)+BendRadius*Mathf.Sin(angle),0,
                    LaneZ+BendRadius*(1-Mathf.Cos(angle))+Mathf.Max(0,walked-WindowRun-WindowCurve));
            }
            if(carrying) CarryWindowCup();
        }

        DriverPose barista;
        Transform serviceCup;
        float lastReach,releaseTime;
        static readonly Vector3 ExchangePoint=new Vector3(HatchX+.077f,1.118f,-2.695f);

        void BuildBarista()
        {
            var person=Customer(new Vector3(HatchX-.025f,0,-2.063f),0);
            person.name="Barista";
            person.localRotation=Quaternion.Euler(0,180,0);
            barista=person.GetComponent<DriverPose>();
            var uniform=barista.face.sharedMaterials;
            uniform[1]=Costume("male_casualsuit01_diffuse","E4BFA1",.13f,normal:true);
            barista.face.sharedMaterials=uniform;

            // Waxed canvas waist apron with a folded pocket and ties at the back.
            const string canvas="583C32",binding="976744";
            var apron=Group(barista.spine,"Waist apron",Vector3.zero);
            Loft(apron,"Barista apron",canvas,.71f,
                S(-.168f,.41f,.326f,.017f,.027f),S(-.16f,.412f,.326f,.017f,.027f),
                S(.014f,.384f,.31f,.019f),S(.084f,.363f,.276f,.025f));
            Loft(apron,"Apron binding",binding,.73f,
                S(.063f,.377f,.294f,.024f),S(.105f,.37f,.286f,.024f));
            Detail(apron,"Pocket",0,-.056f,.18f,.21f,.138f,.013f,canvas,.005f);
            Detail(apron,"Turned seam",0,.007f,.187f,.209f,.012f,.005f,binding,.002f);
            Detail(apron,"Knot",.022f,.08f,-.125f,.044f,.038f,.03f,binding,.009f);
            foreach(int side in new[]{-1,1})
                Detail(apron,"Tie",.022f+.026f*side,.004f,-.145f,.024f,.16f,.008f,binding,.003f,12,side*19);
            Batch(apron,"Coffee uniform");
            var shade=new Contacts();
            shade.Patch(0,.005f,0,.291f,.45f,.13f,.21f,.52f);
            PlaceContacts(person,"Pedestrian shadow",shade);
            serviceCup=TakeawayCup(person,"Service cup");
        }

        internal void ShowBarista(bool onDuty,bool open,float progress)
        {
            if(!onDuty || !open || !hatchOpen || !hatch || !hatch.gameObject.activeSelf)
            {
                if(barista && barista.gameObject.activeSelf) barista.gameObject.SetActive(false);
                lastReach=0;
                return;
            }
            if(!barista) BuildBarista();
            var body=barista.transform;
            var camera=Camera.main;
            bool visible=!camera || (camera.transform.position-body.TransformPoint(new Vector3(0,1.59f,.11f))).sqrMagnitude>.35f*.35f;
            if(body.gameObject.activeSelf!=visible) body.gameObject.SetActive(visible);
            if(!visible) return;

            bool serving=progress>=0 && WindowReady;
            if(serviceCup.gameObject.activeSelf!=serving) serviceCup.gameObject.SetActive(serving);
            // Present at the sill, lift over the track, then draw back after the guest takes it.
            float reach;
            if(serving)
            {
                lastReach=reach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,.95f,progress));
                releaseTime=Time.time;
            }
            else reach=lastReach*Mathf.SmoothStep(1,0,(Time.time-releaseTime)/.55f);

            barista.OnStandby(Time.time);
            if(!serving && reach<=0) return;
            barista.spine.localRotation*=Quaternion.Euler(11*reach,0,0);
            barista.head.localRotation*=Quaternion.Euler(9+(serving?16*(1-reach):0),0,0);
            var drink=Vector3.Lerp(new Vector3(.084f,1.028f,.351f),body.InverseTransformPoint(ExchangePoint),reach);
            drink.y+=.074f*Mathf.Sin(Mathf.PI*reach);
            serviceCup.localPosition=drink;
            var palm=drink+new Vector3(.048f,.065f,-.022f);
            if(!serving)
            {
                // Ease the wrist back to its resting stance after releasing the cup.
                float recover=Mathf.SmoothStep(0,1,(Time.time-releaseTime)/.55f);
                var hand=barista.limbs[1].hand;
                var rest=hand.localRotation;
                HoldCup(barista,Vector3.Lerp(palm,hand.localPosition,recover));
                hand.localRotation=Quaternion.Slerp(hand.localRotation,rest,recover);
            }
            else HoldCup(barista,palm);
        }

        Transform TakeawayCup(Transform parent,string label)
        {
            var cup=Group(parent,label,Vector3.zero);
            Loft(cup,"Tapered paper","F2E4CB",1,S(0,.061f,.061f),S(.111f,.088f,.088f));
            Loft(cup,"Kraft sleeve","BA8051",1,S(.042f,.074f,.074f),S(.084f,.085f,.085f));
            Round(cup,"Rim",0,.112f,0,.094f,.008f,Dark,0);
            Round(cup,"Lid",0,.119f,0,.087f,.01f,Dark,0);
            Batch(cup,"Handed coffee");
            return cup;
        }

        internal void HandOffWindowCup()
        {
            if(!WindowReady) return;
            carrying=departing=true;
            if(serviceCup) serviceCup.gameObject.SetActive(false);
            windowCup=TakeawayCup(windowBuyer.transform,"Window cup");
            CarryWindowCup();
        }

        // Keep the drink upright through the turn. Override just the carrying
        // arm after the normal stride so the shoes still plant at the same pace.
        void CarryWindowCup()
        {
            var lift=Mathf.SmoothStep(0,1,pickup);
            var drink=Vector3.Lerp(windowBuyer.transform.InverseTransformPoint(ExchangePoint),
                new Vector3(.184f,1.116f+.25f*(windowBuyer.spine.localPosition.y-.946f),.338f),lift);
            drink.y+=.062f*Mathf.Sin(Mathf.PI*lift);
            windowCup.localPosition=drink;
            HoldCup(windowBuyer,drink+new Vector3(.042f,.064f,-.024f));
        }

        static void HoldCup(DriverPose actor,Vector3 palm)
        {
            var arm=actor.limbs[1];
            var chest=actor.spine;
            var shoulder=chest.localPosition+chest.localRotation*new Vector3(.188f,.466f,.025f);
            var wrist=palm-Vector3.forward*.113f;
            var axis=wrist-shoulder;
            float along=(axis.sqrMagnitude+.297f*.297f-.264f*.264f)/(2*axis.magnitude);
            var pole=Vector3.ProjectOnPlane(new Vector3(.34f,-1,-.62f),axis).normalized;
            var elbow=shoulder+axis.normalized*along+pole*Mathf.Sqrt(Mathf.Max(0,.297f*.297f-along*along));
            arm.upper.SetLocalPositionAndRotation(elbow,Quaternion.FromToRotation(Vector3.up,shoulder-elbow));
            arm.lower.SetLocalPositionAndRotation(wrist,Quaternion.FromToRotation(Vector3.up,elbow-wrist));
            arm.upper.localScale=arm.lower.localScale=Vector3.one;
            arm.hand.SetLocalPositionAndRotation(palm,Quaternion.Euler(0,-11,0));
        }

        // The public footpath is beyond the guard rail. A single pooled passer-by
        // turns out of sight behind the brick returns, never entering the guest flow.
        DriverPose pedestrian;
        float streetWait=2.6f, streetTravel;
        int streetDirection=-1;

        internal void ShowStreet(bool visible)
        {
            if(pedestrian) pedestrian.gameObject.SetActive(visible && streetWait<=0);
            if(!visible) RefreshWindow(false,false,false,0);
        }

        internal void TickStreet(float dt)
        {
            if(dt<=0) return;
            TickWindow(dt);
            if(streetWait>0)
            {
                streetWait-=dt;
                if(streetWait>0) return;
                dt=-streetWait;
                if(!pedestrian)
                {
                    // Reuse the title driver's already loaded mesh and textures.
                    var walker=Customer(Vector3.zero,0);
                    walker.name="Pedestrian";
                    pedestrian=walker.GetComponent<DriverPose>();
                    var outfit=pedestrian.face.sharedMaterials;
                    outfit[1]=Costume("male_casualsuit01_diffuse","FFAA73",.15f,normal:true);
                    pedestrian.face.sharedMaterials=outfit;
                    var shade=new Contacts();
                    shade.Patch(0,.005f,0,.291f,.45f,.13f,.21f,.52f);
                    PlaceContacts(walker,"Pedestrian shadow",shade);
                }
                pedestrian.gameObject.SetActive(true);
            }
            const float radius=.84f, arc=radius*Mathf.PI*.5f, approach=arc+.87f;
            const float west=WestPassage-.25f, east=EastPassage+.25f, straight=east-west;
            const float length=approach*2+straight;
            float step=dt*(streetDirection<0 ? 1.39f : 1.21f);
            streetTravel+=step;
            if(streetTravel>=length)
            {
                streetTravel=0;
                streetWait=streetDirection<0 ? 16 : 25;
                streetDirection=-streetDirection;
                pedestrian.gameObject.SetActive(false);
                return;
            }
            // Parameterise both quarter circles by arc length so the stance foot
            // stays planted through each turn. The projected street is 36 mm down.
            float along=(streetDirection<0 ? length-streetTravel : streetTravel)-approach;
            float bend=along-Mathf.Clamp(along,0,straight);
            float angle=Mathf.Clamp(bend,-arc,arc)/radius;
            float x=west+along-bend+radius*Mathf.Sin(angle);
            float z=-5.82f-radius*Mathf.Cos(angle)+Mathf.Max(0,Mathf.Abs(bend)-arc);
            float y=Mathf.SmoothStep(-.036f,0,(z+5.97f)/.21f);
            var heading=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*streetDirection;
            pedestrian.transform.SetLocalPositionAndRotation(new Vector3(x,y,z),Quaternion.LookRotation(heading));
            float glance=Mathf.SmoothStep(1,0,Mathf.Abs(x+2.6f)/1.8f);
            pedestrian.Stride(step,-streetDirection*glance);
        }

        // Ground-project the lane at street level, then turn up at the opposite
        // building line. All vertices are fixed in world space as the player moves.
        void Avenue(Transform parent)
        {
            const int steps=144;
            const int columns=steps+1;
            const int rows=41;
            var vertices=new Vector3[columns*rows];
            var uv=new Vector2[vertices.Length];
            var indices=new int[steps*(rows-1)*6];
            int n=0;
            for(int row=0;row<rows;row++)
            {
                float r=2.73f+19.27f*Mathf.Pow(Mathf.Min(row/22f,1),1.68f);
                float h=-.036f+1.86f*Mathf.Max(0,row-22);
                for(int i=0;i<=steps;i++)
                {
                    float u=i/(float)steps;
                    float angle=(u-.5f)*Mathf.PI;
                    int v=row*columns+i;
                    vertices[v]=new Vector3(-2.06f-r*Mathf.Sin(angle),h,-2.52f-r*Mathf.Cos(angle));
                    // Crop begins 840 pixels below the top of the 8192 x 4096 sphere.
                    uv[v]=new Vector2(u,840f/2048+Mathf.Atan2(h-1.58f,r)*2/Mathf.PI);
                    if(i==steps || row==rows-1) continue;
                    indices[n++]=v; indices[n++]=v+columns; indices[n++]=v+1;
                    indices[n++]=v+1; indices[n++]=v+columns; indices[n++]=v+columns+1;
                }
            }
            var mesh=new Mesh {name="Street projection",vertices=vertices,uv=uv,triangles=indices};
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            models.Add(mesh.name,mesh);
            var facade=Part(parent,"Evening avenue",mesh,"10141B").GetComponent<MeshRenderer>();
            facade.shadowCastingMode=ShadowCastingMode.Off;
            var mat=facade.sharedMaterial;
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap",Resources.Load<Texture2D>("Surfaces/EveningAvenue"));
            mat.SetColor("_EmissionColor",new Color(1.02f,1.03f,1.05f));
            mat.SetFloat("_Smoothness",0);
        }

        void CityBike(Transform parent)
        {
            var t=Group(parent,"Cycle stand",new Vector3(-4.038f,0,-4.975f));
            t.localRotation=Quaternion.Euler(0,-14,0);
            Cord(t,"Sheffield stand",Frame,.024f,new Vector3(-.38f,0,-.123f),
                new Vector3(-.38f,.69f,-.123f),new Vector3(-.36f,.748f,-.123f),
                new Vector3(-.3f,.77f,-.123f),new Vector3(.3f,.77f,-.123f),
                new Vector3(.36f,.748f,-.123f),new Vector3(.38f,.69f,-.123f),new Vector3(.38f,0,-.123f));
            void Loop(string name,string finish,Vector3 centre,float radius,float thickness)
            {
                var path=new Vector3[49];
                for(int j=0;j<path.Length;j++)
                {
                    float a=Mathf.PI*j/24;
                    path[j]=centre+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*radius;
                }
                Cord(t,name,finish,thickness,path);
            }
            const string paint="B45131";
            var crank=new Vector3(-.107f,.287f,0);
            var saddle=new Vector3(-.267f,.793f,0);
            var fork=new Vector3(.391f,.725f,0);
            foreach(int side in new[]{-1,1})
            {
                float x=.526f*side;
                var hub=new Vector3(x,.34f,0);
                Loop("Tyre"+side,Rubber,hub,.32f,.021f);
                Loop("Rim"+side,Frame,hub,.293f,.009f);
                Round(t,"Hub",x,.34f,0,.045f,.127f,Alloy);
                for(int j=0;j<10;j++)
                    Detail(t,"Spoke",x,.34f,0,.0026f,.579f,.0026f,Frame,0,0,j*18);
                var end=new Vector3(.526f,.34f,0)+Vector3.forward*.055f*side;
                Cord(t,"Fork"+side,paint,.014f,end,fork+Vector3.forward*.02f*side);
                var rear=end+Vector3.left*1.052f;
                Cord(t,"Stay"+side,paint,.012f,saddle,rear,crank+Vector3.forward*.045f*side);
            }
            Cord(t,"Down tube",paint,.022f,fork,crank,saddle,fork);
            Cord(t,"Seat post",Frame,.014f,saddle,new Vector3(-.305f,.931f,0));
            Detail(t,"Saddle",-.31f,.939f,0,.253f,.054f,.152f,Rubber,.025f);
            Cord(t,"Stem",Frame,.016f,fork,new Vector3(.325f,.962f,0),new Vector3(.429f,1.01f,0));
            Detail(t,"Bar",.429f,1.01f,0,.022f,.022f,.536f,Frame,.006f);
            foreach(int sign in new[]{-1,1})
            {
                Round(t,"Grip",.429f,1.01f,.238f*sign,.033f,.145f,Rubber);
                Detail(t,"Crank",-.107f,.287f+.081f*sign,.068f*sign,.026f,.179f,.019f,Alloy,.004f);
                Detail(t,"Pedal",-.107f,.287f+.161f*sign,.126f*sign,.081f,.023f,.112f,Rubber,.006f);
            }
            Loop("Chainring",Alloy,crank+Vector3.forward*.064f,.092f,.011f);
            Cord(t,"Chain",Dark,.005f,new Vector3(-.107f,.379f,.064f),new Vector3(-.54f,.37f,.064f),
                new Vector3(-.54f,.31f,.064f),new Vector3(-.107f,.195f,.064f));
            Batch(t,"Bicycle");
            var shade=new Contacts();
            foreach(float x in new[]{-.526f,.526f}) shade.Patch(x,-.001f,0,.136f,.047f,.021f,.119f,.76f);
            shade.Patch(0,-.001f,0,1.23f,.16f,.072f,.28f,.28f);
            PlaceContacts(t,"Bicycle contacts",shade);

            // Reuse the baked geometry and the shop's Sheffield stand. Change only
            // the display frame finish, leaving the parked bicycle untouched.
            var model=Object.Instantiate(t,parent,false);
            model.name="Window bicycle";
            model.localPosition=new Vector3(-9.56f,.63f,-2.145f);
            model.localRotation=Quaternion.Euler(0,9,0);
            foreach(var part in model.GetComponentsInChildren<MeshRenderer>())
                if(part.sharedMaterial==Paint(paint)) part.sharedMaterial=Paint("267C78");
        }
    }
}
