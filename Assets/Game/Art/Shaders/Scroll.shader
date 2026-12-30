// The scroll of what Ren can do, over the whole screen: old paper that will not lie flat, rolled up at both sides, and the fire that eats a hole into it, behind which somebody moves.
// What is written on it is one long picture (_Ink, dark on white), laid on by ScrollView. All lengths are pixels of a screen 1080 high.
Shader "Game/UI/Scroll"
{
    Properties
    {
        _MainTex("Unused", 2D) = "white" {}
        [NoScaleOffset] _Ink("What Is Written", 2D) = "white" {}
        [NoScaleOffset] _Paper("Paper", 2D) = "white" {}
        [NoScaleOffset] _Film("Who Moves Behind It", 2D) = "black" {}
        _Screen("Screen", Vector) = (1920,1080,0,0)
        _Sheet("Half Width, Half Height, Middle Shown, Whole Length", Vector) = (760,340,0,4800)
        _Hole("Middle Of The Hole Along The Scroll, Its Height, How Far It Burns, How Hot The Rim", Vector) = (0,0,0,0)
        _Card("A Small Sheet In The Air: No Dark Round It", Float) = 0
        _Moment("Time, Picture, Visible, Looked At", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _Ink, _Paper, _Film;
            float4 _Screen, _Sheet, _Hole, _Moment;
            float _Card;
            static const float FRAMES = 5;

            struct Seen { float4 at : SV_POSITION; float2 uv : TEXCOORD0; };
            Seen Vert(appdata_base v) { Seen o; o.at = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }

            float Hash(float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.13); }
            float Noise(float2 p) { float2 i = floor(p), f = p - i; f *= f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y); }
            float Cloud(float2 p) { return Noise(p) * .55 + Noise(p * 2.13 + 7.1) * .29 + Noise(p * 4.31 + 3.7) * .16; }

            // Our sheet of old paper is not made to be repeated: it is laid there and back again, so that no seam shows, and without its edges.
            float3 Old(float2 at) { float2 k = abs(frac(at * .5) * 2 - 1); return tex2Dlod(_Paper, float4(.24 + .52 * k, 0, 0)).rgb; }

            // How high the paper stands at that place along it, and how steeply it rises: long waves and the memory of having been rolled.
            float2 Wave(float s)
            {
                float a = s * .0071 + 1.3, b = s * .0163 + .4, c = s * .031;
                return float2(9 * sin(a) + 5 * sin(b) + 1.6 * sin(c), 9 * .0071 * cos(a) + 5 * .0163 * cos(b) + 1.6 * .031 * cos(c));
            }

            // On the small sheet the fire is broad and burns no hole: it goes over the paper and leaves the words behind it.
            float2 Round() { return float2(lerp(1.12, 2.3, _Card), 1); }

            // Outside the hole above 0, in pixels; its edge is eaten, not cut.
            float Off(float2 q)
            {
                float2 d = q - _Hole.xy; float r = length(d / Round()), much = _Hole.z * 208;
                return r - much + (Cloud(q * .016) - .5) * 92 * smoothstep(0, .4, _Hole.z) + (Noise(q * .11) - .5) * 13;
            }

            // The same without what is small: flames do not repeat every tooth of the rim.
            float Near(float2 q) { float2 d = q - _Hole.xy; return length(d / Round()) - _Hole.z * 208 + (Noise(q * .016) * .55 + .22 - .5) * 92 * smoothstep(0, .4, _Hole.z); }

            float3 Heat(float x) { return float3(1.9, .62, .13) * x + float3(.9, .75, .32) * x * x * 1.2; }

            float4 Figure(float2 uv, float picture)
            {
                if (any(uv < 0) || any(uv > 1)) return 0;
                picture = clamp(picture, 0, FRAMES * FRAMES - 1); float a = floor(picture), b = min(a + 1, FRAMES * FRAMES - 1);
                float2 ca = float2(fmod(a, FRAMES), FRAMES - 1 - floor(a / FRAMES)), cb = float2(fmod(b, FRAMES), FRAMES - 1 - floor(b / FRAMES));
                return lerp(tex2Dlod(_Film, float4((ca + uv) / FRAMES, 0, 0)), tex2Dlod(_Film, float4((cb + uv) / FRAMES, 0, 0)), picture - a);
            }

            float4 Frag(Seen i) : SV_Target
            {
                float2 p = (i.uv - .5) * _Screen.xy; p.y -= 40 * (1 - _Card);
                float W = _Sheet.x, H = _Sheet.y, time = _Moment.x;
                float dark = .74 + .16 * saturate(length(p / _Screen.xy) * 1.4); dark *= 1 - _Card;
                float3 colour = 0; float alpha = dark;

                float s = p.x + _Sheet.z; float2 wave = Wave(s);
                float bulge = p.x / max(W, 1); // seen from before its middle: the ends come a little nearer
                float y = (p.y - wave.x) / (1 + .035 * bulge * bulge); s += wave.y * 70;
                float2 q = float2(s, y);
                float torn = H - 5 * Noise(float2(s * .023, sign(y) * 9)) - 3 * Noise(float2(s * .13, sign(y) * 5)) - 15 * smoothstep(.80, .93, Noise(float2(s * .017, sign(y) * 31)));
                float inside = torn - abs(y), across = W - abs(p.x);

                float hot = _Hole.w, off = hot > .001 ? Off(q) : 999;
                // The sheet throws a shadow into the dark behind it.
                alpha = max(alpha, dark + .2 * exp(-max(0, -inside) / 26) * step(0, across));
                if (across > 0 && inside > 0)
                {
                    float whole = max(smoothstep(-1, 1.5, off), _Card) * saturate(inside * .8);
                    if (whole > .001)
                    {
                        float3 paper = Old(float2(s, y) / 760 + .37);
                        paper *= .86 + .22 * Cloud(q * .0052 + 3); // stains of damp
                        paper = lerp(paper, paper * float3(.62, .50, .36), saturate(exp(-inside / 26) * (.45 + .5 * Noise(q * .02))));
                        float2 uv = float2(s / _Sheet.w, y / (2 * H) + .5);
                        float3 ink = uv.x > 0 && uv.x < 1 ? tex2Dlod(_Ink, float4(uv, 0, 0)).rgb : 1;
                        ink = lerp(1, ink, 1 - .24 * smoothstep(.62, .85, Noise(q * .045))); // worn off here and there
                        float3 c = paper * ink;
                        // Light from above at the left: slopes that look to it are bright.
                        float slope = wave.y * 3.1 + (Noise(float2(s * .0095, y * .0036)) - .5) * .16;
                        c *= 1 - slope * 1.35; c *= .93 + .012 * wave.x;
                        float crease = frac(s / 151.0) - .5; c *= 1 - .10 * exp(-crease * crease * 9000) * Noise(q * .02 + 11);
                        c *= 1 - .62 * exp(-across / 34) - .20 * exp(-across / 130); // the rolls stand over it
                        float look = exp(-pow((s - _Moment.w) / 215, 2)); c *= .66 + .50 * look;
                        // Browned, then black, then glowing where the fire is.
                        if (off < 170)
                        {
                            float away = lerp(max(off, 0), abs(off), _Card), brown = exp(-away / 34) * saturate(hot * 1.6), black = smoothstep(17 + 16 * Noise(q * .05), 2, off) * saturate(hot * 2) * (1 - _Card);
                            c = lerp(c, c * float3(.45, .26, .13), brown); c = lerp(c, float3(.012, .008, .006), black);
                            c += float3(1.0, .42, .12) * exp(-away / 90) * hot * .30 * (.8 + .2 * sin(time * 11 + 3 * sin(time * 7)));
                            c += Heat(exp(-pow((off - 2.5) / 2.6, 2)) * hot * (.55 + .6 * Noise(q * .06 + time * .9)));
                            c += Heat(smoothstep(.70, .86, Noise(q * .16 + float2(0, -time * .5))) * black * hot * .55);
                        }
                        colour = c * whole; alpha = lerp(alpha, 1, whole);
                    }
                    if (off < 1.5 && _Hole.z > .02 && _Card < .5)
                    {
                        // Behind it: a dark that glows from below, smoke in it, and the one who shows how it is done.
                        float gone = 1 - whole; float2 d = q - _Hole.xy;
                        float smoke = Cloud(d * .0085 + float2(time * .06, -time * .42));
                        float3 deep = float3(.030, .012, .010) + float3(.42, .10, .02) * saturate(.62 - (d.y + 190) / 330) * smoke * 1.5 + float3(.10, .035, .02) * smoothstep(.45, .8, smoke);
                        float2 uv = d / 430 + float2(.5, .5); uv.x += (Noise(float2(d.y * .02, time * 1.7)) - .5) * .008;
                        float3 trail = 0;
                        for (int k = 3; k >= 1; k--) { float4 was = Figure(uv, _Moment.y - k * .95); trail = max(trail, Heat(was.a * dot(was.rgb, .5) * (1 - k * .24)) * .8); }
                        float4 now = Figure(uv, _Moment.y);
                        deep += trail * (1 - now.a);
                        float lit = saturate(.75 - d.y / 420);
                        deep = lerp(deep, now.rgb * (float3(1.35, .92, .66) + float3(.9, .28, .05) * lit * (.8 + .3 * smoke)), now.a);
                        deep *= smoothstep(1, -26, off) * .85 + .15;
                        colour += deep * gone * saturate(_Hole.z * 2.2); alpha = lerp(alpha, 1, gone * saturate(_Hole.z * 2.2));
                    }
                }

                // Flames stand up from the rim, over the paper.
                if (hot > .01 && off < 210 && across > 0)
                {
                    float fire = 0, sway = (Noise(float2(q.y * .021 - time * 2.1, q.x * .012)) - .5) * 34;
                    for (int k = 0; k < 11; k++)
                    {
                        float up = k * 8.4; float2 from = q - float2(sway * k / 11.0, up); float e = Near(from);
                        fire = max(fire, exp(-pow((e - 2) / 13, 2)) * (1 - k / 11.6));
                    }
                    float lick = Noise(float2(q.x * .048, q.y * .020 - time * 3.4)) * .65 + Noise(float2(q.x * .11, q.y * .05 - time * 5.6)) * .35;
                    fire *= smoothstep(.26, .72, lick) * saturate(hot);
                    float3 flame = float3(1.7, .44, .06) * smoothstep(.02, .42, fire) + float3(1.0, .74, .26) * smoothstep(.30, .80, fire);
                    colour += flame * .85; alpha = max(alpha, saturate(fire * 1.6));
                    // Sparks go up from it.
                    float2 g = float2(q.x * .031 + .35 * sin(q.y * .02 + time), q.y * .021 - time * 2.3), cell = floor(g), in_ = frac(g) - .5; float which = Hash(cell);
                    if (which > .90) colour += float3(3.2, 1.25, .25) * smoothstep(.115, .0, length(in_ - (float2(Hash(cell + 3), Hash(cell + 9)) - .5) * .6)) * hot * saturate(1 - off / 200) * step(-60, off);
                }

                // Both ends are still rolled up: the more, the less of it has been drawn off.
                [unroll] for (int side = -1; side <= 1; side += 2)
                {
                    float left = side < 0 ? _Sheet.z - W : _Sheet.w - _Sheet.z - W;
                    float R = 25 + sqrt(max(left, 0) + 420) * .52, mid = side * (W + R * .55), x = (p.x - mid) / R, tall = H + 7;
                    float under = Wave(side * W + _Sheet.z).x * .6; float yy = p.y - under;
                    // Its shadow falls to the right and down.
                    alpha = max(alpha, .97 * exp(-max(0, abs(x) - 1) * 5) * step(abs(yy), tall));
                    float knob = .34 * R, kx = (p.x - mid) / knob;
                    if (abs(kx) < 1 && abs(yy) < tall + 38 && abs(yy) > tall - 14)
                    {
                        float round_ = sqrt(1 - kx * kx), end = tall + 30 + 8 * round_ * sign(yy) * .6;
                        if (abs(yy) < end) { colour = float3(.105, .052, .034) * (.25 + 1.0 * round_ * (.75 + .5 * smoothstep(.5, -.7, kx))) + .10 * exp(-pow((kx + .42) / .13, 2)); alpha = 1; if (abs(abs(yy) - tall - 24) < 2.4) colour = float3(.42, .29, .10) * round_; }
                    }
                    if (abs(x) < 1)
                    {
                        float round_ = sqrt(1 - x * x), flat_ = R * .17; // seen from a little above
                        float lower = -tall - flat_ * round_, upper = tall - flat_ * round_;
                        if (yy > lower && yy < upper)
                        {
                            float turned = asin(x) * R; float3 c = Old(float2(turned + side * 300 + _Sheet.z * side, yy) / 760) * .80;
                            c *= .84 + .25 * Cloud(float2(turned + _Sheet.z, yy) * .012 + side * 5);
                            c *= .14 + .98 * round_ * (.62 + .50 * smoothstep(.8, -.7, x)); // light from the left
                            c *= 1 - .5 * exp(-(yy - lower) / 9) - .35 * exp(-(upper - yy) / 10);
                            float lip = x + side * .52; c *= 1 - .5 * exp(-pow(lip * R / 2.2, 2)); // where the sheet comes off it
                            colour = c; alpha = 1;
                        }
                        float2 cap = float2(x, (yy - tall) / flat_); float r = length(cap);
                        if (r < 1 && !(abs(kx) < 1 && yy > tall - flat_ * .33))
                        {
                            float ang = atan2(cap.y, cap.x) / 6.2832, rings = frac(r * R / 6.5 - ang);
                            colour = float3(.46, .36, .22) * (.45 + .55 * smoothstep(.02, .30, rings) * smoothstep(1, .75, rings)) * (.75 - .2 * x); alpha = 1;
                        }
                    }
                }
                return float4(colour, alpha) * _Moment.z;
            }
            ENDHLSL
        }
    }
}
