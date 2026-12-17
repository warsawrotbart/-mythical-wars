using UnityEngine;
using static MythicalWars.Game.HamletPaths;

namespace MythicalWars.Game
{
    internal sealed class HamletLayout
    {
        readonly HamletMesh m = new HamletMesh();
        readonly HamletPaths paths;
        readonly System.Random random = new System.Random(147);
        float R(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
        readonly HamletMeadow meadow;
        public HamletLayout(HamletPaths map,HamletMeadow terrain) { paths=map; meadow=terrain; }

        void Trail(float width,params Vector2[] nodes)
        {
            for(int j=1;j<nodes.Length;j++)
            {
                var a=nodes[j-1]; var b=nodes[j];
                var v=Vector2.Perpendicular((b-a).normalized)*width/2;
                meadow.Road(a,b,width);
                // Keep the original seeded scatter sequence: it also positions solid obstacles.
                for(int i=0;i<Vector2.Distance(a,b)/3;i++)
                {
                    var q=Vector2.Lerp(a,b,R(0,1))+v*R(-.88f,.88f);
                    meadow.Brush(q.x,q.y,R(1,5),false);
                }
            }
        }
        void Fence(float x,float y,float endX,float endY)
        {
            float dx=endX-x,dy=endY-y;
            int n=Mathf.CeilToInt(Mathf.Abs(dx)/25+Mathf.Abs(dy)/16);
            paths.Block(x+dx/2,y+dy/2,Mathf.Abs(dx)+2,Mathf.Abs(dy)+2);
            for(int i=0;i<=n;i++)
            {
                float t=(float)i/n;
                meadow.Post(x+dx*t,y+dy*t);
                m.Box(x+dx*t,y+dy*t,0,2.4f,1.7f,R(.78f,1),0x6d4a36);
            }
            for(int i=0;i<3;i++)
                m.Box(x+dx/2,y+dy/2,.17f+i*.205f,Mathf.Abs(dx)+1,Mathf.Abs(dy)+1,.135f,0x956b44);
        }
        void Yard(float x,float y,float street,bool home=false)
        {
            float side=Mathf.Sign(street-y),w=home?78:68;
            float top=y-65*side,bottom=y+74*side;
            Fence(x-w,top,x+w,top);
            foreach(int s in new[]{-1,1})
            {
                Fence(x+s*w,top,x+s*w,bottom);
                Fence(x+s*w,bottom,x+s*17,bottom);
            }
            Trail(17,new Vector2(x,y+side*25),new Vector2(x,street));
            paths.Block(x,y,82,52);
            meadow.Brush(x+4,y+4,85,true);
            meadow.Brush(x+w-22,y+side*47,32,true);
            m.Box(x,y,0,82,52,.28f,0x544d42);
            for(int i=0;i<10;i++)
                m.Box(x,y,.28f+.203f*i,80+i%2*4,50+i%2*2,.201f,i%2==0?0x966742:0x805038);
            m.Roof(x,y,2.30f,96,63,1.67f,home?0xc99c5a:0xaa8653);
            // Ridge bindings and a lintel help distinguish the entrance from the back wall.
            for(int i=-3;i<=3;i++)
            {
                float a=x+10*i;
                m.Quad(At(a,y,3.98f),At(a+1.4f,y,3.98f),At(a+1.4f,y+31.5f,2.31f),At(a,y+31.5f,2.31f),0x926f48);
            }
            m.Box(x,y+side*28,2.04f,25,5,.15f,0x71442b);
            if(home)
            {
                m.Box(x+13,y+side*28,.58f,5,1,1.4f,0xf5dfb1);
                m.Box(x+13,y+side*29,.74f,5,1,.13f,0xa53d27);
            }
            m.Box(x+22,y-6,3,7,5,1.19f,0x776a57);
            m.Box(x+22,y-6,4.18f,9,7,.14f,0x594f47);
            m.Box(x,y+side*26,.2f,17,2,1.9f,0x493024);
            m.Box(x,y+side*30,0,24,8,.20f,0xa37c55);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(x+s*24,y+side*26,1,13,2,.81f,0x51382b);
                m.Box(x+s*24,y+side*27,1.09f,10,1,.62f,0xffd48c);
                m.Box(x+s*24,y+side*28,1,1,1,.81f,0x694430);
            }
            float shed=x+w-23;
            m.Box(shed,y+side*46,0,30,19,1.38f,0x735138);
            m.Roof(shed,y+side*46,1.38f,34,23,.82f,0x8a603e);
            paths.Block(shed,y+side*46,30,19);
            paths.Block(x,y-side*44,w*2-17,21);
            m.Box(x,y-side*44,0,w*2-17,21,.06f,0x765034);
            for(int i=0;i<12;i++)
                for(int j=0;j<3;j++)
                    m.Cone(x-w+16+i*(2*w-32)/11,y-side*(37+j*7),.08f,.23f,.33f,j%2==0?0x648047:0x91a655);
        }
        void Tree(float x,float y,float r)
        {
            paths.Block(x,y,8*r,5*r);
            meadow.Tree(x,y,r,random.Next(3)!=0);
        }
        void Water()
        {
            for(int y=-280;y<860;y+=4)
            {
                float a=River(y),b=River(y+4);
                void Strip(float r,float h,int c) => m.Quad(At(a-r,y,h),At(a+r,y,h),At(b+r,y+4,h),At(b-r,y+4,h),c);
                Strip(76,.033f,0x938762);Strip(69,.035f,0x648f83);Strip(55,.038f,0x406d70);
                m.Cone(a+R(-54,54),y,.042f,R(.08f,.48f),0,0x85aaa0,6,.12f);
                if(y<288||y>357)
                    for(int i=0;i<7;i++)
                        m.Cone(a+(i%2==0?-1:1)*R(58,74),y+R(-4,4),.04f,.074f,R(.22f,.77f),0x858444,4);
            }
            for(int i=0;i<24;i++)m.Box(1098+i*8,324,.05f,7.8f,52,.10f,i%2==0?0x9f7756:0xb18960);
            foreach(int y in new[]{299,349})
            {
                Fence(1094,y,1286,y);
                for(int x=1094;x<=1286;x+=48)m.Box(x,y,0,5,3,1.16f,0x735138);
            }
            for(int i=0;i<12;i++)m.Box(1088+i*8,156,.05f,7.8f,26,.1f,0xa5825f);
            for(int j=0;j<3;j++)m.Box(1199,156,.07f,14-j*4,34+j*6,.12f,0x684532);
            m.Box(1199,156,.43f,7,33,.015f,0x372b23);
        }
        public Mesh Build(Transform root,Material mat)
        {
            for(int i=0;i<3500;i++)
            {
                float x=R(-240,1780),y=R(-140,716);
                meadow.Brush(x,y,R(10,36),false);
            }
            Trail(35,new(-370,303),new(145,337),new(250,322),new(354,288),new(467,270),new(585,291),new(657,304),new(743,295),new(828,274),new(896,275),new(984,290),new(1095,324),new(1286,324),new(1375,301),new(1450,252),new(1590,185),new(1860,123));
            Trail(16,new(984,290),new(1010,217),new(1045,179),new(1112,156));
            Trail(16,new(582,290),new(543,392),new(572,470),new(545,625));
            Trail(15,new(577,464),new(726,391),new(906,395),new(954,365),new(984,290));
            Trail(15,new(193,329),new(247,260),new(247,167),new(207,89));
            Yard(896,181,275,true); Yard(354,183,290); Yard(642,186,302); Yard(413,409,276);
            Water();
            for(int i=0;i<38;i++)
            {
                float x=R(1440,1780);
                float y=252-(x-1450)*.44f+(i%2==0?1:-1)*R(62,107);
                Tree(x,y,R(.7f,1.12f));
            }
            meadow.Brush(616,278,34,true);
            m.Box(616,278,0,31,20,.75f,0x82755e);
            m.Box(616,278,.75f,23,14,.01f,0x293d3b);
            foreach(int s in new[]{-1,1})m.Box(616+13*s,278,0,3,2,2,0x6a4830);
            m.Roof(616,278,2,42,27,.71f,0x9d6943);
            paths.Block(616,278,31,20);
            m.Box(983,268,0,3,2,1.8f,0x513522);
            m.Box(988,268,1.44f,27,2,.29f,0xcf984b);
            m.Box(978,268,1.05f,22,2,.23f,0xa6733e);
            paths.Block(983,268,4,3);
            for(int i=0;i<16;i++)
            {
                float x=R(838,1020),y=R(451,541);
                m.Cone(x,y,0,.76f,1.75f,0xc39c52);paths.Block(x,y,21,13);
            }
            for(int i=0;i<12;i++)
                m.Box(341+i*21,57,.01f,17,66,.31f,i%2==0?0xbb9c4c:0xc9a756);
            foreach(Vector2 p in new Vector2[]{new(215,195),new(273,137),new(480,153),new(518,187),new(540,218),new(731,223),new(752,209),new(780,157),new(1010,98),new(1023,137),new(1067,259),new(216,413),new(278,444),new(303,480),new(501,516),new(765,353),new(743,338),new(815,478),new(1049,447),new(1088,393),new(1351,224),new(1378,199),new(1480,346),new(1516,310)})
                Tree(p.x,p.y,R(.8f,1.25f));
            for(int i=0;i<720;i++)
            {
                float x=R(-275,1810),y=R(-180,751);
                if(Mathf.Abs(x-River(y))<100||Mathf.Abs(y-324)<75&&x<220||x>1380&&y>109&&y<337)continue;
                if(y<22||y>568||x<160||x>1275&&(y<112||y>472)) Tree(x,y,R(.7f,1.35f));
            }
            return m.Attach(root,mat,"Belchitsy terrain");
        }
    }
}
