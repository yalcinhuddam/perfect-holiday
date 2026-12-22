Shader "Hidden/Holiday/CoastStencil" {
 Properties { _MainTex("Reference",2D)="white"{} }
 SubShader {
  Cull Off ZWrite Off ZTest Always
  Pass {
   CGPROGRAM
   #pragma editor_sync_compilation
   #pragma target 3.0
   #pragma vertex vert_img
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   // Artboard pixels, top-left origin. Only the controls are visible in the UI pass.
   float panel(float2 p,float2 centre,float2 halfSize,float radius){
       float2 d=abs(p-centre)-halfSize+radius;
       return saturate(.5+radius-length(max(d,0))-min(max(d.x,d.y),0));
   }
   float disk(float2 p,float2 centre,float radius){return saturate(.5+radius-distance(p,centre));}
   // Twelve cells in the unused band below the header. The two rows store
   // the ink and the outline separately so adjacent glyphs cannot overpaint.
   float3 numeral(int n){
       if(n==0)return float3(358,92,13);
       if(n==1)return float3(1357,92,8);
       if(n==2)return float3(853,91,11);
       if(n==3)return float3(1484,91,11);
       if(n==4)return float3(865,92,13);
       if(n==5)return float3(346,92,11);
       if(n==6||n==9)return float3(879,91,12);
       if(n==7)return float3(677,106,9);
       if(n==8)return float3(1190,106,10);
       if(n==10)return float3(1367,92,5);
       return float3(171,106,8);
   }
   float digitAlpha(float2 local,float3 sampleRect,float height){
       float2 q=local*height/15+float2(sampleRect.z,height)*.5;
       q=clamp(q,.5,float2(sampleRect.z,height)-.5);
       float2 uv=(sampleRect.xy+q)/float2(1536,1024);
       float3 col=tex2Dlod(_MainTex,float4(uv.x,1-uv.y,0,0)).rgb;
       #if !defined(UNITY_COLORSPACE_GAMMA)
       col=LinearToGammaSpace(col);
       #endif
       float edge=max(abs(local.x)-sampleRect.z*7.5/height,abs(local.y)-7.5);
       return saturate((min(col.r,min(col.g,col.b))-.08)*1.09)*saturate(.51-edge);
   }
   float4 typeCell(float2 p){
       int n=(int)floor(p.x/24);
       float2 local=fmod(p,24)-12;
       float3 source=numeral(n);
       float ht=n==7||n==8?13:n==1?14:n==2||n==3||n==6||n==9?16:15;
       if(n==9)local=-local;
       if(p.y<24)return float4(1,1,1,digitAlpha(local,source,ht));
       float a=0;
       [unroll] for(int k=0;k<8;k++){
           float angle=k*.78539816;
           a=max(a,digitAlpha(local+float2(cos(angle),sin(angle))*1.8,source,ht));
       }
       return float4(1,1,1,a);
   }
   float4 frag(v2f_img i):SV_Target {
       float2 p=float2(i.uv.x,1-i.uv.y)*float2(1536,1024);
       float3 c=tex2D(_MainTex,i.uv).rgb;
       #if defined(UNITY_COLORSPACE_GAMMA)
       float3 rgb=c;
       #else
       float3 rgb=LinearToGammaSpace(c);
       #endif
       // Reuse blank rows for the three sets of numerals. Keep the original
       // foreground colour, baseline and partial coverage around each stroke.
       if((p.y>=400&&p.y<452)||(p.y>=452&&p.y<480&&p.x>=931&&p.x<982)){
           bool price=p.y>=452;
           bool star=p.y>=428&&!price;
           float srcY=price?p.y-452+745:star?p.y-428+101:p.y-400+87;
           float3 ink=tex2D(_MainTex,float2(i.uv.x,1-srcY/1024)).rgb;
           #if defined(UNITY_COLORSPACE_GAMMA)
           float3 srgb=ink;
           #else
           float3 srgb=LinearToGammaSpace(ink);
           #endif
           float alpha=1;
           if(star){
               // Only the ink belongs to the number. The coloured track must stay live.
               float bright=min(srgb.r,min(srgb.g,srgb.b));
               alpha=saturate((bright-.045)*1.08);
               ink=float3(.975,.98,1);
           }
           if(price)alpha=max(saturate((.87-srgb.r)*8),saturate((srgb.b-.72)*7));
           return float4(ink,alpha);
       }
       float mask=0;
       if(p.x>=120&&p.x<984&&p.y>=150&&p.y<294)return typeCell((p-float2(120,150))/3);
       // Take the unprinted centre of each progress track, keeping both rounded ends.
       if(p.y>=101&&p.y<125){
           if(p.x>152&&p.x<210)c=tex2D(_MainTex,float2(138.5/1536,i.uv.y)).rgb;
           if(p.x>=607&&p.x<662)return float4(c,1);
           if(p.x>=1234&&p.x<1249)return float4(c,1);
       }
       // Only the white and gold strokes belong to the in-world decals.
       if(p.y>711&&p.y<810&&p.x>875&&p.x<1007){
           if(p.x>897&&p.x<933&&p.y>742&&p.y<777)
               return float4(c,max(saturate((rgb.g-rgb.r)*7),saturate((.56-rgb.r)*8)));
           return float4(1,1,1,saturate((rgb.b-.73)*4.2));
       }
       if(p.y>468&&p.y<498&&p.x>552&&p.x<708)
           return float4(1,1,1,saturate((rgb.b-.72)*4.1));
       if(p.x>=235&&p.x<271&&p.y>=580&&p.y<612){
           float2 arrow=p-float2(253.5,596.5);
           float shape=min(12.-abs(arrow.y),10.-abs(arrow.x)-.55*arrow.y);
           return float4(c,saturate((.57-rgb.b)*5)*saturate(shape+1));
       }
       if(p.x>173&&p.x<341&&p.y>604&&p.y<686){
           float2 d=abs(p-float2(256,646));
           if((d.x>71||d.y>28)&&d.x>36){
               float alpha=saturate((rgb.b-.64)*3.3);
               float dist=abs(length(max(d-float2(52,9),0))-23);
               float gold=saturate(1-dist/7)*saturate((d.x-38)/8);
               return float4(1,lerp(.84,.99,alpha),lerp(.15,.93,alpha),max(alpha,gold*.68));
           }
       }
       if(p.x>=240&&p.x<363&&p.y>=701&&p.y<762){
           float2 u=p-float2(240,701)+float2(22,671);
           if(u.y>=707&&u.x>87&&u.x<132)u.x=167-u.x;
           float3 strokeRGB=tex2D(_MainTex,float2(u.x/1536,1-u.y/1024)).rgb;
           #if !defined(UNITY_COLORSPACE_GAMMA)
           strokeRGB=LinearToGammaSpace(strokeRGB);
           #endif
           return float4(1,1,1,saturate((strokeRGB.b-.72)*3.9));
       }
       // The animated hand and its path are independent sprites.
       if(p.x>=88&&p.x<133&&p.y>=707&&p.y<754){
           float y=p.y;
           float left=y<715?max(89.,94.-(y-708)*1.5):y<732?89.+(y-715)*.72:y<740?92.:92.+(y-740)*1.65;
           float top=p.x<104?max(708.,709.+(p.x-97)*1.13):max(715.,714.+(p.x-121)*1.25);
           float bottom=min(752.,min(742.+(p.x-94)*.55,744.+(130.-p.x)*.75));
           float side=min(p.x-left,131.-p.x);
           float alpha=saturate(min(side,min(y-top,bottom-y))+.65);
           return float4(c,alpha);
       }

       if(p.y<231){
           float x=p.x-(p.x>1024?1026:p.x>511?513:0);
           float2 q=float2(x,p.y);
           if(p.y<142){
               if(x<92)mask=x>=90&&p.y>104?0:max(disk(q,float2(53,103),22),smoothstep(.11,.32,rgb.r));
               else if(x<276){
                   if(p.y<97)mask=max(saturate((rgb.r-.25)*5),saturate((.46-rgb.b)*10));
                   else mask=panel(q,float2(179,113),float2(87,15),15);
               }else{
                   mask=max(panel(q,float2(345,100),float2(51,20.5),21),panel(q,float2(453,100),float2(48.5,20.5),21));
                   if(x<334)mask=max(mask,saturate((rgb.r-.2)*10)+saturate((rgb.g-rgb.b-.02)*6));
                   if(x>401&&x<451)mask=max(mask,saturate((rgb.r-.26)*6));
                   // Sample blank navy from the same counter, leaving the values to Unity.
                   if((x>337&&x<382||x>455&&x<491)&&p.y>86&&p.y<114)
                       c=tex2D(_MainTex,float2((x<400?339.5:456.5)/1536,i.uv.y)).rgb;
               }
           }else{
               mask=panel(q,float2(40.5,175),float2(26.5,26.5),15);
           }
       }else if(p.y>900){
           if(p.x>1026){
               mask=max(panel(p,float2(1283.5,970),float2(241,46),46),disk(p,float2(1283,959),52));
           }else{
               mask=max(panel(p,float2(580,970),float2(38,36),16),disk(p,float2(589,938),15));
               mask=max(mask,disk(p,float2(958.5,968.5),39.5));
               mask=max(mask,saturate(.5+(1-length((p-float2(254,980))/float2(47,35.5)))*35));
           }
       }else if(p.x>1026){
           if(p.y>730)mask=disk(p,float2(1489,783),33.5);
           else if(p.x<1120){
               mask=max(panel(p,float2(1068,639),float2(34,33),14),disk(p,float2(1100,605),14));
               mask=max(mask,max(disk(p,float2(1059,609),12),disk(p,float2(1078,609),12)));
           }else if(p.y>509&&p.y<546&&p.x>1402&&p.x<1449)mask=saturate((.37-rgb.b)*8);
       }else if(p.y<400){
           mask=max(disk(p,float2(638,354),27),disk(p,float2(885,351),27));
       }else if(p.y>470&&p.y<499){
           mask=saturate((.39-rgb.b)*9);
       }
       return float4(c,saturate(mask));
   }
   ENDCG
  }
 }
}
