#include "gerak.hpp"
#include <initializer_list>
#include <cassert>
#include <cmath>

void test_geometry() {
    const Rect s{0.0f,0.0f,1920.0f,1080.0f};
    const Rect e{1360.0f,230.0f,464.0f,693.0f};
    for(int i=0;i<=100;i++){
        float t=i/100.0f;
        Rect r1 = move_panel(s,e,t,false);
        Rect r2 = move_panel(s,e,t,true);
        for(const Rect p:{r1,r2}){
         assert(p.w>=e.w-.03f&&p.h>=e.h-.03f);
         assert(p.x<=e.x+.03f&&p.y<=e.y+.03f);
         assert(p.x+p.w>=e.x+e.w-.03f&&p.y+p.h>=e.y+e.h-.03f);
         assert(p.x>=-.03f&&p.y>=-.03f&&p.x+p.w<=1920.03f&&p.y+p.h<=1080.03f);
         if(i==0||i==100){auto goal=i?e:s;assert(std::fabs(goal.w-p.w)+std::fabs(goal.h-p.h)+std::fabs(goal.x-p.x)+std::fabs(goal.y-p.y)<.05f);}
        }
        if(i==50)assert(std::fabs(r1.y-r2.y)>18);
        assert(r1.w>0.0f && r2.w>0.0f);
    }
}
int main(){
 test_geometry();
 for(Rect p:{Rect{96,230,1232,693},Rect{1360,230,464,693}})for(int i=0;i<=300;i++)for(bool arc:{true,false}){
   Rect full={0,0,1920,1080};float t=i/300.f;
   Rect a=move_panel(full,p,t,arc),b=move_panel(p,full,1.f-t,arc);
   assert(std::fabs(a.x-b.x)+std::fabs(a.y-b.y)+std::fabs(a.w-b.w)+std::fabs(a.h-b.h)<.05f);
   assert(a.x<=p.x+.02f&&a.y<=p.y+.02f&&a.x+a.w>=p.x+p.w-.02f&&a.y+a.h>=p.y+p.h-.02f);
 }
}
