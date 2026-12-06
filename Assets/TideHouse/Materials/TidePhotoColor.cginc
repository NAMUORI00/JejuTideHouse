#ifndef TIDE_PHOTO_COLOR_INCLUDED
#define TIDE_PHOTO_COLOR_INCLUDED

// Scene-linear color from the world's materials. Keep the curve in material space
// so the player's avatar shaders and the handheld camera's own effects stay independent.
half3 TidePhotoColor(half3 rgb, half night)
{
    rgb = max(rgb, 0.0h);
    half luma = dot(rgb, half3(.2126h, .7152h, .0722h));
    half mid = smoothstep(.035h, .43h, luma);
    half toe = 1.0h - smoothstep(.008h, .15h, luma);
    rgb *= lerp(.91h, 1.085h, mid) + toe * lerp(.12h, .40h, night);
    // A single gain preserves the hue of the solar disc, gold reflections and violet aurora.
    half peak = max(max(rgb.r, rgb.g), rgb.b);
    half excess = max(peak - .68h, 0.0h);
    half shoulder = .68h + excess / (1.0h + 3.125h * excess);
    return rgb * min(1.0h, shoulder / max(peak, .001h));
}

half3 TideReefColor(half3 rgb, half night)
{
    // Gentle separation of amber blades and blue water using the existing pigments.
    half marine = smoothstep(.006h, .12h, rgb.b - rgb.r);
    half3 bias = lerp(half3(1.045h, 1.0h, .98h), half3(.89h, .99h, 1.13h), marine);
    return TidePhotoColor(rgb * lerp(bias, half3(1, 1, 1), night * .65h), night);
}
#endif
