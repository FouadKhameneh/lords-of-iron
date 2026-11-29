#ifndef MIDDLE_EARTH_SETTLEMENT_FADE
#define MIDDLE_EARTH_SETTLEMENT_FADE
// Both meshes use the same screen-space pattern and keep complementary pixels.
void ClipSettlement(float2 pixel,float detail,float distant){
    float pattern=frac(52.9829189*frac(dot(floor(pixel),float2(.06711056,.00583715))));
    clip(distant>.5?pattern-detail:detail-pattern-.000001);
}
#endif
