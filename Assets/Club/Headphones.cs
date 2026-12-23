using UnityEngine;

namespace Club
{
    public sealed partial class ClubRoom
    {
        Transform headsetPrototype;

        // Cross sections along X form the ear cushions, hard shells and inset control discs.
        void Ear(Transform parent,string name,string finish,int sign,float a,float b,float width,float height)
        {
            var pad=Loft(parent,name,finish,.91f,
                S(a,width*.82f,height*.83f),S(a+.002f,width*.965f,height*.96f),
                S(a+.004f,width,height),S(b-.003f,width,height),
                S(b-.001f,width*.965f,height*.96f),S(b,width*.88f,height*.88f));
            pad.SetLocalPositionAndRotation(new Vector3(0,.012f,-.013f),
                Quaternion.Euler(0,0,-90*sign)*Quaternion.Euler(0,90,0));
        }

        GameObject Headset(Transform head)
        {
            if(headsetPrototype)
            {
                var clone=Object.Instantiate(headsetPrototype,head,false);
                clone.name="Headphones";
                return clone.gameObject;
            }
            var phones=Group(head,"Headphones",Vector3.zero);
            for(int i=-1;i<=1;i+=2)
            {
                Ear(phones,"Memory foam",Leather,i,.074f,.102f,.092f,.112f);
                Ear(phones,"Driver shell",Shell,i,.101f,.12f,.088f,.106f);
                Ear(phones,"Copper rim",Trim,i,.118f,.126f,.069f,.083f);
                Ear(phones,"Cup inset",Rubber,i,.12f,.13f,.064f,.078f);
                Ear(phones,"Badging",Frame,i,.128f,.136f,.032f,.038f);
                for(int j=-1;j<=1;j++)
                    Detail(phones,"Emblem",i*.136f,.012f,-.013f+j*.006f,.002f,.016f,.003f,
                        j==0?Trim:Stitch,.0008f,-18);
                Cord(phones,"Yoke "+i,Frame,.004f,new(.109f*i,.016f,-.057f),
                    new(.109f*i,.048f,-.051f),new(.105f*i,.069f,-.028f),
                    new(.104f*i,.072f,-.004f),new(.109f*i,.052f,.02f),new(.109f*i,.018f,.029f));
                Detail(phones,"Slider",i*.101f,.083f,-.011f,.009f,.047f,.019f,Alloy,.003f,0,i*7);
                Detail(phones,"Guide",i*.099f,.098f,-.009f,.014f,.028f,.026f,Rubber,.004f,0,i*9);
            }
            // A padded elliptical spring with a soft inner lip.
            var arc=new Vector3[25];
            for(int strip=-1;strip<=1;strip++)
            {
                for(int j=0;j<arc.Length;j++)
                {
                    float angle=(j-12)*.104f;
                    arc[j]=new Vector3(.101f*Mathf.Sin(angle),.069f+.11f*Mathf.Cos(angle),
                        -.014f+.021f*Mathf.Cos(angle)+strip*.01f);
                }
                Cord(phones,"Bridge "+strip,strip==0?Shell:Leather,.007f,arc);
            }
            Cord(phones,"Boom",Frame,.0028f,new(-.115f,-.011f,.012f),new(-.116f,-.029f,.055f),
                new(-.101f,-.041f,.089f),new(-.077f,-.045f,.113f),new(-.049f,-.044f,.123f));
            Detail(phones,"Windscreen",-.044f,-.044f,.125f,.033f,.017f,.017f,Suede,.008f,0,0,-21);
            Detail(phones,"Activity",-.058f,-.041f,.129f,.002f,.003f,.003f,Ice,.001f);
            Batch(phones,"Headphones");
            headsetPrototype=phones;
            return phones.gameObject;
        }
    }
}
