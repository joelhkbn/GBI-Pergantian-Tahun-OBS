#pragma once
struct Rect {float x,y,w,h;};
inline Rect move_panel(Rect a, Rect b, float t, bool arc) {
    float area_a = a.w * a.h;
    float area_b = b.w * b.h;
    Rect F, S;
    if (area_a >= area_b) {
        F = a;
        S = b;
    } else {
        F = b;
        S = a;
    }
    bool a_is_smaller = (area_a < area_b);
    if (a_is_smaller) {
        t = 1.0f - t;
    }
    float u = t * t * (3.0f - 2.0f * t);
    float x_prog = u;
    float y_prog = (arc ? u * u : u);
    Rect res;
    res.x = F.x + (S.x - F.x) * x_prog;
    res.y = F.y + (S.y - F.y) * y_prog;
    res.w = F.w + (S.w - F.w) * x_prog;
    res.h = F.h + (S.h - F.h) * y_prog;
    return res;
}
