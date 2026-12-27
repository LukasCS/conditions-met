// Moves the body parts of a unit. Built by Units.cs, driven by SetUnitAnimation (one number for each renderer, no Animator).
//   number: bits 0-7 phase, 8-11 activity (CM.Core.Activity), 12-13 team, 14-17 flash of a hit, 18-23 variant (hair, skin, size)
//   jointA: xyz joint of the parent (shoulder, hip), w height of the hips.  jointB: xyz own joint, w = part + 32 x style
//   styles: 0 work tool, 1 sword, 2 spear, 3 bow, 4 sling, 5 heavy two-hand weapon, 6 machine; + 8 = sits on an animal or stands on wheels
#ifndef CM_UNIT_POSE
#define CM_UNIT_POSE

#define PART_BODY 0
#define PART_HEAD 1
#define PART_ARM_L 2
#define PART_ARM_R 3
#define PART_FOREARM_L 4
#define PART_FOREARM_R 5
#define PART_LEG_L 6
#define PART_LEG_R 7
#define PART_SHIN_L 8
#define PART_SHIN_R 9
#define PART_TOOL_R 10
#define PART_TOOL_L 11
#define PART_SKIRT 12
#define PART_ANIMAL 13
#define PART_PAW 14       // 14..19: front left, front right, middle left, middle right, back left, back right
#define PART_NECK 20      // head of the animal
#define PART_BUNDLE 21    // only seen while something is carried
#define PART_CAPE 22
#define PART_TAIL 23
#define PART_WHEEL 24      // turns while the unit moves
#define PART_THROW 25      // arm of a throwing machine
#define PART_RAM 26        // log that swings along Z

// Turns: X = the top goes to the front, Y = to the right (seen from above clockwise), Z = to the left side of the body.
void CMTurnX(inout float3 p, inout float3 n, float3 o, float a)
{
    float s, c; sincos(a, s, c); p -= o;
    p = float3(p.x, p.y * c - p.z * s, p.y * s + p.z * c) + o; n = float3(n.x, n.y * c - n.z * s, n.y * s + n.z * c);
}
void CMTurnY(inout float3 p, inout float3 n, float3 o, float a)
{
    float s, c; sincos(a, s, c); p -= o;
    p = float3(p.x * c + p.z * s, p.y, p.z * c - p.x * s) + o; n = float3(n.x * c + n.z * s, n.y, n.z * c - n.x * s);
}
void CMTurnZ(inout float3 p, inout float3 n, float3 o, float a)
{
    float s, c; sincos(a, s, c); p -= o;
    p = float3(p.x * c - p.y * s, p.x * s + p.y * c, p.z) + o; n = float3(n.x * c - n.y * s, n.x * s + n.y * c, n.z);
}

float CMS(float a, float b, float x) { return smoothstep(a, b, x); }

void CMPose(inout float3 p, inout float3 n, inout float4 colour, out float flash, float4 jointA, float4 jointB, float4 extra)
{
    uint user = unity_RendererUserValue;
    float phase = (user & 255) / 256.0;
    uint activity = (user >> 8) & 15, team = (user >> 12) & 3, variant = (user >> 18) & 63;
    flash = ((user >> 14) & 15) / 15.0;

    int code = (int)(jointB.w + 0.5), part = code & 31, style = code / 32;
    bool rides = style >= 8; if (rides) style -= 8;
    float hip = jointA.w;
    float TAU = 6.2831853;
    float s = sin(phase * TAU), co = cos(phase * TAU), alive = _Time.y * 2.6 + variant * 1.7;

    // ---- the pose: angles in radians. Arms and legs: positive = to the front. tool = tilt from upright to the front, in the world ----
    float bodyX = 0.02 + 0.015 * s, bodyY = 0, bodyZ = 0, up = 0.004 * s, headX = 0, headY = 0.25 * sin(alive * 0.21) * saturate(sin(alive * 0.13) * 3), headZ = 0;
    float armL = 0.10, armR = 0.15, outL = 0.10, outR = 0.10, elbL = 0.35, elbR = 0.35, legL = 0, legR = 0, kneeL = 0.04, kneeR = 0.04;
    float toolR = 0.35, toolL = 0, sway = 0, fall = 0; bool bundle = false, hideTool = false;
    if (style == 0) { armR = 0.35; elbR = 1.9; toolR = -0.75; }
    if (style == 1) { elbR = 1.25; toolR = 0.30; armL = 0.25; elbL = 1.0; }
    if (style == 2) { armR = 0.35; elbR = 1.0; toolR = 0.04; outR = 0.22; armL = 0.2; elbL = 0.9; }
    if (style == 3) { armL = 0.30; elbL = 0.75; toolL = 0.30; }
    if (style == 4) { armR = 0.2; elbR = 0.8; toolR = 3.0; }
    if (style == 5) { armR = 0.45; elbR = 1.75; toolR = -0.70; outR = 0.2; outL = 0.2; }

    if (activity == 1 || activity == 3)                    // walk, carry
    {
        float k = style == 1 || style == 2 || style == 0 || style == 5 ? 0.35 : 1;
        bodyX = 0.13; bodyZ = 0.05 * s; bodyY = -0.10 * s;
        up = -0.07 * hip * s * s;
        legL = 0.68 * s; legR = -0.68 * s;
        kneeL = 0.10 + 1.0 * saturate(co); kneeR = 0.10 + 1.0 * saturate(-co);
        armL -= 0.55 * s; armR += 0.55 * s * k; elbL += 0.25;
        headX = -0.08; sway = 0.35;
        if (activity == 3) { armL = 0.95 + 0.05 * co; armR = armL; elbL = elbR = 0.55; outL = outR = 0.02; bundle = true; hideTool = true; bodyX = 0.02; }
    }
    else if (activity == 2 || activity == 4)               // gather, build: the tool hits at 0.5
    {
        float high = 1 - CMS(0.28, 0.5, phase) + CMS(0.56, 1.0, phase);
        if (activity == 2)
        {
            armL = armR = lerp(0.95, 2.55, high); elbL = elbR = lerp(0.15, 0.75, high); toolR = lerp(1.95, -0.55, high);
            outL = outR = -0.22; bodyX = lerp(0.55, -0.12, high); headX = lerp(-0.25, 0.1, high);
            legL = 0.45; kneeL = lerp(0.55, 0.15, high); legR = -0.35; kneeR = 0.15; up = -0.06 * hip * (1 - high);
        }
        else
        {
            armR = lerp(1.0, 2.1, high); elbR = lerp(0.35, 1.3, high); toolR = lerp(1.75, 0.0, high);
            armL = 0.95; elbL = 0.5; bodyX = 0.35 + 0.08 * (1 - high); headX = 0.05;
            legL = 1.15; kneeL = 1.55; legR = -0.25; kneeR = 1.35; up = -0.30 * hip;
        }
        sway = 0.1;
    }
    else if (activity == 5)                                // attack: the hit is at 0.5
    {
        float wind = CMS(0.04, 0.34, phase) * (1 - CMS(0.40, 0.50, phase));
        float hit = CMS(0.40, 0.50, phase) * (1 - CMS(0.64, 0.98, phase));
        float hold = CMS(0.02, 0.22, phase) * (1 - CMS(0.74, 0.98, phase));
        if (style == 2)                                    // spear: back, then a long thrust
        {
            toolR = lerp(toolR, 1.52, hold); armR = lerp(lerp(armR, -0.75, wind), 1.35, hit); elbR = lerp(lerp(elbR, 1.75, wind), 0.12, hit);
            armL = lerp(armL, 1.05, hold); elbL = lerp(elbL, 0.5, hold); bodyY = -0.35 * wind + 0.30 * hit; bodyX = 0.30 * hit - 0.05 * wind;
        }
        else if (style == 3)                               // bow: draw, let go at 0.5
        {
            float draw = CMS(0.14, 0.40, phase) * (1 - CMS(0.50, 0.53, phase));
            armL = lerp(armL, 1.52, hold); elbL = lerp(elbL, 0.03, hold); toolL = lerp(toolL, 0, hold); outL = lerp(outL, -0.06, hold);
            armR = lerp(armR, 1.50, hold); elbR = lerp(elbR, lerp(0.35, 2.35, draw), hold); outR = lerp(outR, lerp(-0.45, 0.35, draw), hold);
            bodyY = 0.18 * hold; bodyX = -0.06 * draw; headX = 0.02;
        }
        else if (style == 4)                               // sling: circles over the head, lets go at 0.5
        {
            armR = lerp(lerp(armR, 2.75, wind), 1.2, hit); elbR = lerp(lerp(elbR, 0.35, wind), 0.1, hit); outR = 0.15 + 0.2 * wind * sin(phase * 60);
            toolR = lerp(3.0, 3.0 + phase * TAU * 6, step(phase, 0.5)); if (phase > 0.5) toolR = lerp(1.6, 3.0, CMS(0.55, 0.9, phase));
            armL = lerp(armL, 1.2, wind); bodyX = 0.35 * hit - 0.12 * wind; bodyY = 0.35 * hit - 0.25 * wind;
        }
        else if (style == 1)                               // sword: over the shoulder and down across
        {
            armR = lerp(lerp(armR, 2.55, wind), 1.05, hit); elbR = lerp(lerp(elbR, 1.05, wind), 0.10, hit); toolR = lerp(lerp(toolR, -0.75, wind), 1.95, hit);
            armL = lerp(armL, 0.75, hold); elbL = lerp(elbL, 1.15, hold); bodyY = 0.35 * wind - 0.45 * hit; bodyX = -0.12 * wind + 0.32 * hit;
        }
        else                                               // tool, club: with both hands
        {
            armR = lerp(lerp(armR, 2.75, wind), 0.95, hit); armL = lerp(lerp(armL, 2.75, wind), 0.95, hit);
            elbR = lerp(lerp(elbR, 0.65, wind), 0.12, hit); elbL = lerp(lerp(elbL, 0.65, wind), 0.12, hit); outL = outR = lerp(0.1, -0.2, hold);
            toolR = lerp(lerp(toolR, -0.85, wind), 2.0, hit); bodyX = -0.22 * wind + 0.55 * hit;
        }
        legL = 0.55 * hit + 0.15 * hold; kneeL = 0.55 * hit + 0.1; legR = -0.45 * hit - 0.15 * hold; kneeR = 0.15; up = -0.09 * hip * hit;
        headX = -0.6 * bodyX; sway = 0.5 * hit;
    }
    else if (activity == 6)                                // held in the hand of the player: kicks and looks up
    {
        legL = 0.55 * s; legR = -0.55 * s; kneeL = 0.75 + 0.35 * co; kneeR = 0.75 - 0.35 * co;
        armL = 2.35 + 0.30 * co; armR = 2.35 - 0.30 * co; outL = outR = 0.55; elbL = elbR = 0.55; toolR = 0.6 + 0.2 * s; hideTool = style == 0;
        headX = -0.55; bodyZ = 0.10 * s; bodyX = 0.08; sway = 0.2;
        if (rides) headX = -0.4;
    }
    else if (activity == 7)                                // stunned
    {
        bodyX = 0.30 + 0.08 * co; bodyZ = 0.16 * s; headX = 0.35; headZ = 0.35 * s; headY = 0.3 * co;
        armL = 0.35; armR = 0.35; elbL = elbR = 0.25; toolR = lerp(toolR, 1.9, 0.8); legL = legR = 0.45; kneeL = kneeR = 0.85; up = -0.10 * hip;
    }
    else if (activity == 8)                                // dying: 0 stands, 1 lies on the back
    {
        float d = phase * 256.0 / 255.0;
        fall = CMS(0.18, 0.80, d); float kneel = CMS(0, 0.30, d) * (1 - CMS(0.45, 0.9, d));
        legL = legR = 0.7 * kneel + 0.12 * fall; kneeL = 1.3 * kneel + 0.25 * fall; kneeR = 1.3 * kneel + 0.05; up = -0.22 * hip * kneel;
        armL = lerp(armL, 1.3, kneel) + 0.4 * fall; armR = lerp(armR, 0.8, kneel) + 0.2 * fall; outL = 0.1 + 0.9 * fall; outR = 0.1 + 0.8 * fall;
        headX = 0.4 * kneel - 0.15 * fall; bodyX = 0.25 * kneel; toolR = lerp(toolR, 1.4, d);
    }

    // ---- colours of the side, hair and skin ----
    int group = (int)(extra.y + 0.5);
    if (group == 1) colour.rgb *= team == 2 ? float3(0.36, 0.075, 0.56) : team == 1 ? float3(0.55, 0.040, 0.028) : float3(0.35, 0.33, 0.30);
    else if (group == 2) { uint t = variant & 3; colour.rgb *= t == 0 ? float3(0.92, 0.52, 0.32) : t == 1 ? float3(0.74, 0.37, 0.20) : t == 2 ? float3(1.0, 0.64, 0.44) : float3(0.45, 0.21, 0.11); }
    else if (group == 3) { uint t = (variant >> 2) & 3; colour.rgb *= t == 0 ? float3(0.14, 0.055, 0.02) : t == 1 ? float3(0.05, 0.03, 0.025) : t == 2 ? float3(0.42, 0.19, 0.045) : float3(0.30, 0.075, 0.02); }
    else if (group == 4) colour.rgb *= team == 2 ? float3(0.20, 0.17, 0.26) : float3(0.88, 0.50, 0.08);

    // ---- from the outer part to the body ----
    float3 shoulder = jointA.xyz, own = jointB.xyz;
    if (part == PART_BUNDLE && !bundle) p = own;
    if (hideTool && part == PART_TOOL_R) p = own;
    bool left = part == PART_ARM_L || part == PART_FOREARM_L || part == PART_TOOL_L;
    bool right = part == PART_ARM_R || part == PART_FOREARM_R || part == PART_TOOL_R;
    if (left || right)
    {
        float arm = left ? armL : armR, elb = left ? elbL : elbR, outw = left ? outL : outR;
        float3 at = part == PART_ARM_L || part == PART_ARM_R ? own : shoulder;
        if (part == PART_TOOL_L || part == PART_TOOL_R)
        {
            CMTurnX(p, n, own, (left ? toolL : toolR) + arm + elb - bodyX);
            CMTurnX(p, n, (own + shoulder) * 0.5, -elb);
        }
        else if (part == PART_FOREARM_L || part == PART_FOREARM_R) CMTurnX(p, n, own, -elb);
        CMTurnX(p, n, at, -arm);
        CMTurnZ(p, n, at, left ? -outw : outw);
    }
    else if (part == PART_HEAD) { CMTurnZ(p, n, own, headZ); CMTurnX(p, n, own, headX); CMTurnY(p, n, own, headY); }
    else if (!rides && (part >= PART_LEG_L && part <= PART_SHIN_R))
    {
        bool l = part == PART_LEG_L || part == PART_SHIN_L;
        if (part >= PART_SHIN_L) CMTurnX(p, n, own, l ? kneeL : kneeR);
        CMTurnX(p, n, part >= PART_SHIN_L ? shoulder : own, -(l ? legL : legR));
    }
    else if (part == PART_SKIRT)
    {
        // Hangs from the belt. The front half follows the leg that is in front, the back half the other one.
        float swing = rides ? 0.4 : p.z > own.z ? max(max(legL, legR), 0) * 0.8 : min(min(legL, legR), 0) * 0.8;
        float down = saturate((own.y - p.y) / max(hip * 0.6, 0.01));
        CMTurnX(p, n, own, -swing * down);
        p.x += sin(alive * 1.3 + p.z * 5) * 0.02 * hip * down;
    }
    else if (part == PART_CAPE)
    {
        float down = saturate((own.y - p.y) / max(hip, 0.01));
        CMTurnX(p, n, own, (0.12 + sway * 1.6 + 0.10 * sin(alive * 1.9 + down * 4)) * down);
    }
    else if (part == PART_WHEEL) { if (activity == 1 || activity == 3 || activity == 6) CMTurnX(p, n, own, phase * TAU); }
    else if (part == PART_THROW) { if (activity == 5) CMTurnX(p, n, own, 2.15 * CMS(0.36, 0.52, phase) * (1 - CMS(0.62, 0.98, phase)) - 0.10 * CMS(0.05, 0.3, phase) * (1 - CMS(0.36, 0.44, phase))); }
    else if (part == PART_RAM) { if (activity == 5) p.z += hip * (0.95 * CMS(0.40, 0.50, phase) * (1 - CMS(0.56, 0.85, phase)) - 0.80 * CMS(0.05, 0.36, phase) * (1 - CMS(0.40, 0.50, phase))); }
    else if (part >= PART_ANIMAL && part <= PART_TAIL)
    {
        if (part >= PART_PAW && part < PART_NECK)
        {
            // Run: front and back legs reach out together, the left ones a little earlier. Six legs: the middle pair goes against them.
            int leg = part - PART_PAW; float late = (leg & 1) * 0.9; int pair = leg / 2;
            float a = activity == 1 || activity == 3 ? 0.75 * sin(phase * TAU - late + (pair == 2 ? 2.5 : pair == 1 ? 4.4 : 0)) : activity == 6 ? 0.45 * sin(phase * TAU * 2 + leg) : 0;
            if (activity == 5) a = pair == 0 ? 0.5 * CMS(0.1, 0.35, phase) * (1 - CMS(0.45, 0.6, phase)) : 0;
            CMTurnX(p, n, own, -a);
        }
        else if (part == PART_NECK) CMTurnX(p, n, own, activity == 1 ? 0.12 * sin(phase * TAU + 1.2) : 0.06 * sin(alive * 0.5));
        else if (part == PART_TAIL) { CMTurnX(p, n, own, activity == 1 ? 0.75 : 0.08); CMTurnY(p, n, own, 0.25 * sin(alive)); }
    }

    // ---- the whole body ----
    float3 hips = float3(0, hip, 0);
    bool onLegs = part >= PART_LEG_L && part <= PART_SHIN_R, animal = part >= PART_ANIMAL && part <= PART_RAM && part != PART_BUNDLE && part != PART_CAPE;
    if (!onLegs && !animal) { CMTurnZ(p, n, hips, bodyZ); CMTurnX(p, n, hips, bodyX * (rides ? 0.6 : 1)); CMTurnY(p, n, hips, bodyY); }
    if (rides)
    {
        float run = (activity == 1 || activity == 3 ? 1 : 0) * (style == 6 ? 0.22 : 1), rear = activity == 5 ? CMS(0.1, 0.35, phase) * (1 - CMS(0.42, 0.55, phase)) * (style == 6 ? 0.15 : 1) : 0;
        CMTurnX(p, n, float3(0, hip * 0.7, -hip * 0.45), 0.09 * run * sin(phase * TAU + 0.8) - 0.16 * rear);
        up = run * 0.07 * hip * sin(phase * TAU) + 0.004 * s;
        if (!animal) up += run * 0.03 * hip * sin(phase * TAU - 1.0);
    }
    p.y += up;
    if (fall > 0)
    {
        if (rides) { CMTurnZ(p, n, float3(0.30 * hip, 0, 0), -1.45 * fall); p.y += 0.10 * hip * fall; }
        else { CMTurnX(p, n, float3(0, 0, -0.25 * hip), -1.50 * fall); p.y += 0.10 * hip * fall; }
    }
    p *= 1 + ((variant >> 3) - 3.5) * 0.014 + flash * 0.05;
}

Varyings CMUnitVertex(Attributes v)
{
    UNITY_SETUP_INSTANCE_ID(v);
    float3 p = v.positionOS.xyz, n = v.normalOS; float flash;
    CMPose(p, n, v.color, flash, v.jointA, v.jointB, v.extra);
    Varyings o = CMFinish(TransformObjectToWorld(p), TransformObjectToWorldNormal(n), v);
    o.brush.w = flash;
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    return o;
}
#endif
