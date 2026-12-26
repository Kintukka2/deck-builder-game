#!/usr/bin/env python3
"""Draws the Expedition's own pictures: artifacts, Silver, map stops and the two people you meet.

  python3 art/expedition/draw.py [name ...]

Flat colours, one shade, one light and a thick dark line, like the port's own icons, so both can stand side by side.
Writes overlay/Assets/Resources/Expedition/<name>.png. Needs node with playwright (Chromium does the painting).
Every picture is ours; none of it is traced from the port. Replace a PNG by hand and the game uses that instead.
"""
import json, os, subprocess, sys, tempfile

INK = '#1d1512'
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../overlay/Assets/Resources/Expedition')
pictures = {}
count = 0


def p(d, fill, shade='', light='', w=5, dark=.24, bright=.38):
    """A shape with its shaded and lit parts kept inside its outline."""
    global count
    count += 1
    inside = ''
    if shade:
        inside += f'<path d="{shade}" fill="#1a0d2b" opacity="{dark}"/>'
    if light:
        inside += f'<path d="{light}" fill="#fff" opacity="{bright}"/>'
    return (f'<clipPath id="c{count}"><path d="{d}"/></clipPath><path d="{d}" fill="{fill}"/>'
            f'<g clip-path="url(#c{count})">{inside}</g>'
            f'<path d="{d}" fill="none" stroke="{INK}" stroke-width="{w}" stroke-linejoin="round" stroke-linecap="round"/>')


def line(d, w=4, color=INK, extra=''):
    return f'<path d="{d}" fill="none" stroke="{color}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round" {extra}/>'


def dot(x, y, r, fill, w=4, rx=None):
    return f'<ellipse cx="{x}" cy="{y}" rx="{rx or r}" ry="{r}" fill="{fill}" stroke="{INK}" stroke-width="{w}"/>'


def spot(x, y, r, fill, opacity=1, rx=None):
    return f'<ellipse cx="{x}" cy="{y}" rx="{rx or r}" ry="{r}" fill="{fill}" opacity="{opacity}"/>'


def turn(angle, x, y, *parts):
    return f'<g transform="rotate({angle} {x} {y})">{"".join(parts)}</g>'


def at(x, y, scale, *parts):
    return f'<g transform="translate({x} {y}) scale({scale})">{"".join(parts)}</g>'


def circle(x, y, r):
    return f'M{x-r} {y}a{r} {r} 0 1 0 {2*r} 0a{r} {r} 0 1 0 {-2*r} 0z'


def spark(x, y, r, fill='#fff'):
    q = r * .22
    return f'<path d="M{x} {y-r}L{x+q} {y-q}L{x+r} {y}L{x+q} {y+q}L{x} {y+r}L{x-q} {y+q}L{x-r} {y}L{x-q} {y-q}z" fill="{fill}"/>'


def picture(name, *parts, size=(128, 128)):
    pictures[name] = (size, ''.join(parts))


# ---- a nation's own artifact ----

tower = 'M34 16Q64 4 94 16L96 100Q82 116 64 121Q46 116 32 100z'
picture('TowerShield',
        p(tower, '#8d99a6', 'M66 0H130V130H66z', 'M38 20Q46 14 54 13L52 104Q44 100 38 94z'),
        p('M52 11Q64 7 76 11V118Q64 124 52 118z', '#c23a31', 'M66 0H90V130H66z'),
        p('M33 52H95V70H33z', '#c23a31', 'M66 40H100V80H66z', w=4),
        dot(64, 61, 15, '#e6b84a', 5), spot(59, 56, 4.5, '#fff', .7),
        *[dot(x, y, 3.4, '#dfe5ea', 2.5) for x, y in ((42, 28), (86, 28), (42, 90), (86, 90))])

boot = 'M20 14H58L56 66Q70 70 82 80Q88 88 86 98H20Q14 90 18 74z'
mud = 'M10 92Q20 84 32 90Q44 82 56 91Q70 84 84 90Q94 96 90 106Q50 114 12 106Q6 98 10 92z'
picture('MuddyBoots',
        at(42, 4, .92, p(boot, '#8a5a34', 'M44 0H100V110H44z', 'M24 24H32V66H24z'), p('M17 10H61V24H17z', '#b07a48', 'M44 0H70V30H44z')),
        at(6, 16, 1, p(boot, '#a06a3e', 'M46 30L100 70V110H20Q50 90 46 30z', 'M26 24H34V64H26z'), p('M17 10H61V26H17z', '#c98f58', 'M46 0H70V30H46z'),
           line('M30 40L46 44M30 52L46 56', 3.5, '#5c3719'), p(mud, '#5f6b2c', 'M10 100Q50 108 94 98V120H0z', 'M20 91Q28 88 34 92L30 96z')),
        spot(112, 62, 4.5, '#5f6b2c'), spot(119, 76, 3, '#5f6b2c'), spot(8, 88, 3.5, '#5f6b2c'))

picture('CaravanBell',
        line('M64 30Q36 20 30 4M64 30Q92 20 98 4', 13), line('M64 30Q36 20 30 4M64 30Q92 20 98 4', 6, '#c23a31'),
        dot(64, 28, 10, '#e6b84a', 5),
        dot(64, 112, 9, '#a9762a', 5),
        p('M64 32Q94 34 94 70Q95 88 106 98Q108 106 100 107H28Q20 106 22 98Q33 88 34 70Q34 34 64 32z', '#f0bf4c', 'M74 20Q90 70 76 120H130V20z', 'M46 46Q40 60 42 82L50 82Q48 60 56 44z'),
        line('M32 88Q64 98 96 88', 4), line('M38 58Q64 66 90 58', 3, '#b07a1f'),
        spark(24, 48, 10, '#ffe9a8'), spark(108, 40, 8, '#ffe9a8'))

lid = 'M44 8H84L100 40L86 120H42L28 40z'
picture('SecondCoffin',
        turn(14, 80, 70, at(24, 4, .88, p(lid, '#4d3a66', 'M64 0H130V130H64z'))),
        turn(-8, 50, 70, at(-10, 6, .94, p(lid, '#8461ad', 'M66 0H130V130H66z', 'M46 14H56L46 42L38 42z'),
             p('M50 20H78L88 42L78 108H50L40 42z', '#9c78c8', 'M66 0H130V130H66z', w=3.5),
             p('M59 32H69V46H82V56H69V88H59V56H46V46H59z', '#f0e6cf', 'M66 0H100V100H66z', w=4))))

picture('CrackedHorn',
        p('M8 40Q20 84 66 92Q96 96 108 70L122 28Q112 14 94 22L88 50Q80 66 60 60Q36 54 26 32z', '#e9dcc0', 'M8 50Q30 100 80 100L130 60L118 40Q100 84 66 78Q28 74 14 38z', 'M28 42Q42 60 64 66L62 70Q36 66 24 46z'),
        p('M92 20Q108 8 124 24Q124 36 116 38Q98 34 90 32z', '#5d4030', 'M108 0H130V50H108z'),
        p('M36 52L50 60L42 82L26 72z', '#7fb8d8', 'M20 66L50 76V90H20z', w=4), p('M4 32Q14 24 28 30L22 42Q12 44 8 42z', '#7fb8d8', '', '', 4),
        line('M70 64L77 74L69 79L79 92', 4.5), line('M77 74L87 72', 3.5),
        spark(103, 96, 8, '#bfe6f5'), spark(20, 100, 6, '#bfe6f5'))

picture('CaptainsLedger',
        turn(-8, 64, 64,
             p('M26 18H104V112H26Q16 110 16 100V28Q16 18 26 18z', '#f3ead2', 'M16 100H104V112H16z', '', 5),
             line('M24 105H100', 2.5, '#a8977a'),
             p('M26 12H104V100H26Q16 100 16 108V24Q16 12 26 12z', '#2f63b5', 'M70 0H130V130H70z', 'M32 18H38V94H32z'),
             line('M28 14V98', 3.5),
             p('M92 12L104 12V24zM92 100H104V88z', '#e6b84a', '', '', 3.5)),
        turn(-8, 64, 64, line('M66 34V80M52 46H80M46 66Q50 82 66 82Q82 82 86 66', 11), dot(66, 30, 7, '#e6b84a', 4),
             line('M66 36V80M52 46H80M46 66Q50 82 66 82Q82 82 86 66', 5, '#e6b84a')))

picture('PracticeMat',
        p('M10 60L84 34L120 86L44 116z', '#d9b36a', 'M44 116L120 86L112 74L36 104z', 'M20 62L82 40L86 46L24 68z'),
        line('M26 78L98 50M36 92L108 64', 3.5, '#a9803d'),
        p('M24 56L36 52L70 105L58 110z', '#3f9b76', '', '', 3.5), p('M70 40L81 36L113 88L101 92z', '#3f9b76', '', '', 3.5),
        p('M4 48L78 20Q92 18 94 32Q94 42 84 45L14 72Q2 74 0 62Q-1 52 4 48z', '#e8c783', 'M0 64L96 30V60H0z', 'M10 50L76 26L78 31L12 56z'),
        dot(85, 32, 11.5, '#c39a50', 5), line('M85 38Q78 34 82 29Q88 26 90 32', 3))

def bomb(x, y, r, tilt=0):
    return turn(tilt, x, y, p(f'M{x-6} {y-r-7}H{x+6}V{y-r+5}H{x-6}z', '#59636e', '', '', 4),
                p(circle(x, y, r), '#38424d', f'M{x-r} {y+r*.2}Q{x} {y+r*.9} {x+r} {y-r*.5}V{y+r+4}H{x-r}z', circle(x - r*.38, y - r*.38, r*.26), 5, .35, .75),
                line(f'M{x} {y-r-8}Q{x+3} {y-r-15} {x+10} {y-r-14}', 3.5, '#d8c7a0'))
picture('BombRack',
        spark(106, 14, 13, '#f28b30'), spark(106, 14, 7, '#ffe27a'),
        bomb(94, 48, 20), bomb(34, 48, 20), bomb(64, 52, 23),
        p('M8 66H120V84H8z', '#a06a3e', 'M8 76H120V90H8z', 'M12 69H116V72H12z'),
        p('M14 84H28V118H14zM100 84H114V118H100z', '#8a5a34', 'M22 80H28V120H22zM108 80H114V120H108z'),
        p('M22 98H106V110H22z', '#a06a3e', 'M22 104H106V112H22z'), dot(20, 75, 3, '#dfe5ea', 2.5), dot(108, 75, 3, '#dfe5ea', 2.5), dot(64, 75, 3, '#dfe5ea', 2.5))

# ---- artifacts for any army: common ----

picture('RationTin',
        p('M30 40Q32 14 60 16Q66 4 80 12Q100 12 98 40z', '#d99a55', 'M70 0H110V50H70z', 'M44 24Q52 20 58 22L54 28z'), line('M52 24L58 34M68 20L74 31M84 22L86 33', 3.5, '#8f5a28'),
        p('M14 40H114V104Q112 114 102 114H26Q16 114 14 104z', '#9fb0ba', 'M72 40H120V120H72z', 'M21 48H28V102H21z'),
        p('M8 32H120V50H8z', '#c4d0d7', 'M72 30H124V54H72z', 'M14 36H114V39H14z'),
        p('M36 60H92V100H36z', '#c23a31', 'M66 56H100V104H66z', '', 4),
        turn(-35, 64, 80, p('M47 75H60V85H47Q42 90 38 85Q36 80 40 80Q36 75 40 73Q44 70 47 75z', '#f3ead2', '', '', 3.5), dot(71, 80, 11, '#e8b06a', 4, 15)))

picture('SilverTooth',
        p('M30 22Q48 10 64 22Q80 10 98 22Q112 40 100 66Q94 82 90 108Q86 122 78 112Q70 92 64 78Q58 92 50 112Q42 122 38 108Q34 82 28 66Q16 40 30 22z', '#c9d3dc', 'M72 6Q98 50 78 122H130V6z', 'M36 30Q46 22 52 28Q40 36 38 56Q30 42 36 30z', 5, .22, .8),
        line('M50 30Q64 40 78 30', 3.5, '#8896a4'), spark(98, 24, 17, '#fff'), spark(20, 88, 9, '#fff'))

picture('WarMap',
        p('M12 26L42 14L84 28L116 16V100L84 114L42 98L12 112z', '#efdcab', 'M42 14L84 28V114L42 98z', 'M18 32L36 25V30L18 37z', 5, .12),
        line('M42 14V98M84 28V114', 3, '#b3965b'),
        p('M20 74L30 56L38 74z', '#7da35a', 'M30 56L38 74H30z', '', 3.5), p('M28 84L36 70L43 84z', '#7da35a', '', '', 3.5),
        line('M24 96Q50 92 54 72Q58 46 82 50', 5, '#c23a31', 'stroke-dasharray="7 9"'),
        line('M88 38L106 56M106 38L88 56', 11), line('M88 38L106 56M106 38L88 56', 5.5, '#c23a31'))

picture('OldWhetstone',
        p('M8 86L92 62L120 78V98L38 122L8 106z', '#8b9087', 'M38 104L120 80V98L38 122zM8 86L38 104V122L8 106z', 'M22 87L90 67L98 72L32 91z'),
        line('M38 104L120 80M38 104V122M38 104L8 88', 3.5), line('M50 88L62 92M74 82L84 85', 3, '#646961'),
        turn(-20, 60, 50, p('M30 56L104 34L118 38L108 50L34 74z', '#d5dee6', 'M32 68L114 44L108 50L34 74z', 'M44 56L100 39L102 42L46 60z', 5, .3, .9),
             p('M30 50L38 78L28 80L20 54z', '#e6b84a', '', '', 4), p('M2 64L22 58L26 72L6 78z', '#8a5a34', 'M4 72L26 66V80H4z', '', 4)),
        spark(98, 54, 13, '#ffd35c'), spark(112, 36, 7, '#ffd35c'), spark(84, 34, 5, '#ffd35c'))

picture('DentedHelmet',
        p('M22 66Q18 18 62 14Q84 12 96 26L88 40L104 42Q108 54 106 66L104 104Q86 116 64 116Q42 116 24 104z', '#a9b6c1', 'M74 10Q90 60 74 120H130V10z', 'M34 60Q34 34 52 26L58 29Q44 40 44 62z'),
        line('M88 40L78 36M88 40L82 50', 3.5),
        p('M58 12H70V66H58z', '#e6b84a', 'M65 8H76V70H65z', '', 4),
        p('M28 62H100V76H28z', '#2a2320', '', '', 4), p('M56 60H72V108L64 114L56 108z', '#c6d0d8', 'M65 56H76V116H65z', '', 4),
        *[line(f'M{x} {y}H{x+9}', 3.5) for x in (36, 82) for y in (86, 95)])

picture('RainBarrel',
        p('M64 26Q104 26 104 38Q104 50 64 50Q24 50 24 38Q24 26 64 26z', '#58b4dd'),
        p('M22 38Q26 52 64 52Q102 52 106 38Q118 74 104 110Q96 120 64 120Q32 120 24 110Q10 74 22 38z', '#a86f3f', 'M76 40Q90 80 78 124H130V40z', 'M30 56H38Q34 80 38 106H32Q24 80 30 56z'),
        line('M46 53Q40 86 47 118M64 54V119M82 53Q88 86 81 118', 3, '#6e4422'),
        p('M17 62Q64 82 111 62L112 74Q64 94 16 74z', '#6e7b86', 'M76 60H120V100H76z', '', 4), p('M21 96Q64 114 107 96L104 108Q64 124 24 108z', '#6e7b86', 'M76 90H120V126H76z', '', 4),
        *[p(f'M{x} {y}Q{x+8} {y+12} {x} {y+17}Q{x-8} {y+12} {x} {y}z', '#8fd6f2', '', '', 3.5) for x, y in ((40, 4), (66, 12), (90, 2))])

picture('LuckyClaw',
        line('M20 6Q24 50 60 48Q96 50 108 6', 9), line('M20 6Q24 50 60 48Q96 50 108 6', 4, '#c23a31'),
        dot(36, 38, 8, '#3f9b76', 4), dot(92, 38, 8, '#3f9b76', 4),
        p('M44 48Q64 36 84 50Q92 82 60 122Q50 124 52 114Q62 82 44 48z', '#f3e7c8', 'M72 40Q82 80 52 122L90 100V40z', 'M54 54Q64 72 62 90L66 84Q68 66 62 52z', 5, .2, .8),
        p('M40 44Q64 30 88 46L84 62Q64 50 46 62z', '#e6b84a', 'M68 30H92V66H68z', 'M50 47L60 42V47L52 51z', 5), spark(100, 86, 10, '#ffe27a'), spark(28, 78, 7, '#ffe27a'))

picture('SpareSaddle',
        p('M42 74L36 104H54L56 78z', '#7a4a26', '', '', 4), dot(45, 108, 9, '#c4d0d7', 4.5), spot(45, 108, 4, INK),
        p('M12 30Q18 14 32 22Q40 50 66 50Q90 48 96 24Q104 10 118 22Q122 44 108 62Q104 92 76 94Q50 96 38 74Q14 60 12 30z', '#b26b34', 'M20 40Q50 80 116 40V110H20z', 'M22 28Q26 24 28 28Q36 58 66 58Q62 62 52 60Q26 54 22 28z'),
        line('M34 66Q66 82 104 58', 3.5, '#6b3b17', 'stroke-dasharray="6 7"'),
        p('M96 24Q104 10 118 22L114 32Q106 24 100 34z', '#e6b84a', '', '', 4), p('M12 30Q18 14 32 22L31 33Q22 26 14 38z', '#e6b84a', '', '', 4), dot(74, 78, 6, '#e6b84a', 3.5))

# ---- uncommon ----

picture('MasonsToolbox',
        turn(-14, 40, 40, p('M34 10H46V60H34z', '#c98f58', 'M41 0H50V70H41z', '', 4), p('M20 4H62V24H20z', '#8d99a6', 'M20 14H62V28H20z', 'M24 7H58V10H24z')),
        turn(16, 88, 40, p('M83 44L90 44V66H83z', '#c98f58', '', '', 4), p('M86 2L106 36H66z', '#d5dee6', 'M86 2L106 36H86z', '', 4.5)),
        line('M14 60Q64 14 114 60', 11), line('M14 60Q64 14 114 60', 4.5, '#c98f58'),
        p('M8 60H120V112H8z', '#b5432f', 'M8 88H120V116H8z', 'M14 65H114V70H14z'), p('M8 74H120V86H8z', '#8f2f20', '', '', 3.5),
        p('M54 68H74V92H54z', '#e6b84a', 'M65 66H78V96H65z', '', 4), spot(64, 80, 3.5, INK))

picture('GeneralsWhistle',
        line('M88 30Q116 14 118 60Q120 96 94 118', 8), line('M88 30Q116 14 118 60Q120 96 94 118', 3.5, '#3f7fc4'),
        dot(90, 26, 9, '#c4d0d7', 5), spot(90, 26, 3.5, INK),
        p('M6 38H58Q90 34 94 68Q94 102 60 104Q28 102 28 72V60H6z', '#f0bf4c', 'M28 78Q60 104 96 56V110H20zM6 52H30V62H6z', 'M12 42H56Q64 42 68 45Q60 48 52 47H12z'),
        p('M38 38H56V54H38z', '#2a2320', '', '', 4), dot(61, 72, 14, '#d79f2f', 4.5), spot(57, 68, 4, '#fff', .65),
        line('M10 18L18 26M30 8L32 20M52 8L48 20', 5, '#fff'))

picture('CarrierPigeon',
        p('M4 60Q30 46 48 60Q56 26 84 22Q102 20 106 34L122 42L106 48Q108 84 78 98Q50 108 34 88Q22 84 4 86L18 74z', '#a9b9cb', 'M22 80Q70 90 106 46V120H20z', 'M76 30Q88 24 96 32Q84 32 78 42z'),
        p('M34 66Q58 40 78 62Q70 88 44 90Q54 82 34 66z', '#7f93ab', 'M44 90Q70 88 78 62L70 60Q66 78 44 90z', '', 4.5), line('M50 70L66 68M52 80L64 76', 3),
        p('M106 34L122 42L106 48Q100 42 106 34z', '#f0a63c', '', '', 4), dot(93, 36, 3.6, INK, 0), p('M82 50Q94 58 106 48L104 60Q92 66 82 60z', '#6fb58f', '', '', 3.5),
        line('M60 98V114M60 114H52M60 114H68M74 96V112M74 112H68M74 112H82', 4.5, '#e08a2f'),
        turn(-10, 104, 84, p('M86 70H122V96H86z', '#f6eeda', '', '', 4), line('M86 70L104 84L122 70', 3.5), dot(104, 86, 5, '#c23a31', 3)))

picture('BrokenCrown',
        p('M12 34L36 62L52 22L60 58L70 60L66 74L80 62L96 46L116 34L106 102H22z', '#f0bf4c', 'M66 20Q90 80 68 110H130V20z', 'M24 52L38 70L32 94L28 94z'),
        p('M20 90H108V108H20z', '#d79f2f', 'M66 86H112V112H66z', 'M26 94H100V97H26z'),
        line('M66 74L74 84L66 94L74 107', 4.5), dot(12, 32, 6.5, '#c23a31', 4), dot(52, 20, 6.5, '#c23a31', 4), dot(116, 32, 6.5, '#c23a31', 4),
        dot(40, 99, 4.5, '#58b4dd', 3), dot(92, 99, 4.5, '#58b4dd', 3),
        turn(24, 86, 20, p('M78 34L84 10L94 32L86 28z', '#f0bf4c', 'M84 10L94 32H86z', '', 4.5)))

picture('ButchersHook',
        p('M34 6H94V22H34z', '#8a5a34', 'M34 14H98V26H34z', 'M38 9H90V12H38z'),
        line('M64 22V54Q64 62 76 68Q98 80 92 98Q84 118 60 114Q36 108 36 80', 19), line('M64 22V54Q64 62 76 68Q98 80 92 98Q84 118 60 114Q36 108 36 80', 9.5, '#c4d0d7'),
        line('M61.5 26V54Q62 62 74 70Q90 78 88 94', 3, '#fff'), p('M26 86L37 60L46 86z', '#c4d0d7', 'M37 60L46 86H37z', '', 4.5), spot(36, 86, 5, '#c4d0d7', 1, 7),
        p('M37 60L32 72Q34 82 40 78Q42 72 37 60z', '#c23a31', '', '', 0),
        p('M20 92Q28 104 20 110Q12 104 20 92z', '#c23a31', '', '', 3.5))

# ---- rare ----

picture('CursedThrone',
        spot(64, 70, 58, '#8d3fd1', .22), spot(64, 66, 46, '#8d3fd1', .25),
        p('M30 14L42 26L54 4L64 22L74 4L86 26L98 14L94 76H34z', '#4a3a5e', 'M66 0H110V90H66z', 'M38 32L44 34V68H39z', 5, .3, .22),
        p('M44 34H84V72H44z', '#7a2d55', 'M66 30H90V80H66z', '', 4),
        dot(54, 50, 6, '#e8ff7a', 3.5), dot(74, 50, 6, '#e8ff7a', 3.5), spot(55, 51, 2.5, INK), spot(73, 51, 2.5, INK), line('M52 62L58 66L64 62L70 66L76 62', 3.5),
        p('M18 64H34V92H18zM94 64H110V92H94z', '#5c4a73', 'M27 60H36V96H27zM103 60H112V96H103z'), dot(26, 62, 8, '#e8ff7a', 4.5), dot(102, 62, 8, '#e8ff7a', 4.5),
        p('M26 78H102V94H26z', '#94386a', 'M26 86H102V98H26z', 'M32 81H96V84H32z'), p('M22 94H106L110 120H18z', '#4a3a5e', 'M66 90H114V124H66z', '', 5, .3))

picture('BlackFlag',
        p('M20 10H32V122H20z', '#a06a3e', 'M27 6H36V126H27z', '', 4.5), dot(26, 10, 8, '#e6b84a', 4.5),
        p('M32 18Q54 8 74 20Q96 30 118 18L108 46L120 74Q98 88 74 76Q52 66 32 78z', '#37313d', 'M32 56Q60 48 80 60Q100 66 120 56V90H32z', 'M40 24Q54 18 68 24Q54 24 40 32z', 5, .4, .2),
        dot(74, 42, 13, '#f3ead2', 4, 15), p('M66 52H82V62H66z', '#f3ead2', '', '', 4), spot(68, 43, 4, INK), spot(80, 43, 4, INK), line('M71 56V61M77 56V61', 3),
        p('M58 32L52 22L64 28zM90 32L97 22L84 28z', '#f3ead2', '', '', 3.5))

picture('EmptyChair',
        spot(64, 114, 9, '#000', .2, 50),
        p('M34 10H44V72H34zM84 10H94V72H84z', '#a06a3e', 'M40 0H46V80H40zM90 0H96V80H90z'),
        p('M30 16H98V30H30zM36 40H92V52H36z', '#c98f58', 'M30 24H98V34H30zM36 47H92V56H36z', 'M36 19H92V22H36z'),
        p('M28 78L20 118H32L40 80zM100 78L108 118H96L88 80z', '#8a5a34', '', '', 4.5), p('M44 84L42 108H52L54 84zM84 84L86 108H76L74 84z', '#7a4a26', '', '', 4),
        p('M30 64H98L108 84H20z', '#c23a31', 'M20 76H108V90H20z', 'M36 68H92L94 71H34z'),
        p('M20 82H108V92H20z', '#a06a3e', '', '', 4.5))

# ---- Silver, and what stands on the map ----

picture('Silver',
        p(circle(70, 70, 50), '#7d8b99', '', '', 6), p(circle(60, 60, 50), '#ced8e0', 'M60 60L100 0H130V130H20z', '', 6), p(circle(60, 60, 37), '#b2bfca', 'M20 40Q50 12 90 32L80 20L30 20z', '', 4),
        p('M60 58Q51 44 60 27Q69 44 60 58z', '#f4f8fb', '', '', 4), turn(-42, 60, 74, p('M60 56Q52 44 60 30Q68 44 60 56z', '#f4f8fb', '', '', 4)), turn(42, 60, 74, p('M60 56Q52 44 60 30Q68 44 60 56z', '#f4f8fb', '', '', 4)),
        p('M60 62Q74 66 74 77Q72 88 60 88Q48 88 46 77Q46 66 60 62z', '#f4f8fb', '', '', 4),
        line('M22 50Q26 30 44 20', 6, '#fff'))

picture('StopArmory',
        turn(42, 64, 64, p('M58 4L64 -6L70 4V84H58z', '#d5dee6', 'M64 -8H74V90H64z'), p('M42 82H86V93H42z', '#e6b84a', '', '', 4.5), p('M58 93H70V116H58z', '#8a5a34', '', '', 4.5), dot(64, 120, 7, '#e6b84a', 4.5)),
        turn(-42, 64, 64, p('M58 4L64 -6L70 4V84H58z', '#d5dee6', 'M64 -8H74V90H64z'), p('M42 82H86V93H42z', '#e6b84a', '', '', 4.5), p('M58 93H70V116H58z', '#8a5a34', '', '', 4.5), dot(64, 120, 7, '#e6b84a', 4.5)),
        p('M34 36Q64 44 94 36Q98 80 64 104Q30 80 34 36z', '#c23a31', 'M65 30H110V110H65z', 'M42 46Q46 47 50 47Q50 66 56 80Q42 66 42 46z'), dot(64, 64, 9, '#e6b84a', 4.5))

picture('StopStable',
        p('M16 122Q14 74 34 56Q30 30 52 18Q74 6 92 22L118 40Q126 50 118 60Q106 66 88 64Q84 74 88 88Q96 104 92 122z', '#5fae5a', 'M16 122Q60 110 74 70L122 56V130H16z', 'M50 28Q62 18 76 22Q60 28 54 42z'),
        p('M20 82L8 72L24 68L14 54L32 54L28 38L44 40L44 26L56 30L52 18Q30 28 34 56Q20 70 18 96z', '#e08a2f', '', '', 4),
        dot(80, 34, 7, '#fff', 4), spot(82, 35, 3.4, INK), spot(112, 45, 2.8, INK), line('M88 62Q104 58 118 60', 4),
        p('M92 60L96 68L101 59zM104 58L108 66L112 59z', '#fff', '', '', 3),
        line('M66 14Q58 42 80 66', 11), line('M66 14Q58 42 80 66', 5, '#c23a31'), line('M80 66Q50 80 30 74', 11), line('M80 66Q50 80 30 74', 5, '#c23a31'), dot(79, 65, 6, '#e6b84a', 4))

picture('StopCamp',
        p('M50 12L58 4L64 14L70 4L78 12L122 100H6z', '#e3c48c', 'M64 14L122 100H64z', 'M52 26L56 26L26 92H18z'),
        p('M64 34L88 100H40z', '#5d3b23', '', '', 4.5), line('M64 14V34', 4),
        p('M64 58Q82 78 76 96Q72 108 62 108Q48 106 50 90Q52 80 58 78Q58 68 64 58z', '#f28b30', '', '', 4.5), p('M64 80Q72 90 69 99Q64 106 58 99Q56 90 64 80z', '#ffe27a', '', '', 0),
        turn(8, 64, 112, p('M38 106H90V116H38z', '#8a5a34', '', '', 4)), turn(-8, 64, 112, p('M38 106H90V116H38z', '#a06a3e', '', '', 4)))

picture('StopPaymaster',
        p('M46 34Q18 54 16 86Q18 116 62 116Q108 116 110 86Q108 54 80 34z', '#b98a4e', 'M70 30Q100 80 70 120H130V30z', 'M38 56Q28 68 28 86L35 88Q36 70 46 58z'),
        p('M38 12Q50 20 62 10Q76 20 88 12Q88 26 78 36H48Q38 26 38 12z', '#d1a263', 'M66 6H96V40H66z'), p('M42 32H84V43H42z', '#c23a31', 'M64 28H90V46H64z', '', 4),
        at(33, 50, .47, pictures['Silver'][1]),
        at(82, 82, .36, pictures['Silver'][1]), at(4, 88, .3, pictures['Silver'][1]))

anvil = p('M8 46H34V38H112V54Q92 60 86 74Q86 84 96 92V106H32V92Q44 84 42 70Q18 66 8 46z', '#66727e', 'M8 58Q40 66 112 52V110H30z', 'M36 42H108V46H36z')
picture('StopForge',
        p('M18 104H110V120H18z', '#8a5a34', 'M18 112H110V124H18z'), at(2, 6, 1, anvil),
        turn(28, 70, 26, p('M64 30H74V88H64z', '#c98f58', 'M70 20H78V90H70z', '', 4.5), p('M44 6H94V34H44z', '#a9b6c1', 'M44 20H94V38H44z', 'M49 10H88V14H49z')),
        spark(30, 32, 14, '#f28b30'), spark(30, 32, 7, '#ffe27a'), spark(16, 18, 6, '#ffd35c'), spark(48, 16, 6, '#ffd35c'))


# ---- people ----

coin = lambda x, y, s: at(x, y, s, pictures['Silver'][1])
wood = lambda y, h: (p(f'M0 {y}H260V{y+h}H0z', '#8a5a34', f'M0 {y+h*.55}H260V{y+h}H0z', f'M6 {y+6}H254V{y+11}H6z', 6)
                     + line(f'M24 {y+h*.4}H96M150 {y+h*.72}H236M178 {y+h*.36}H204', 4, '#6b4223'))
eye = lambda x, y: spot(x, y, 7, INK, 1, 6) + spot(x - 2, y - 3, 2, '#fff')

# Behind the counter, with a small dinosaur that checks every coin with its teeth.
picture('Paymaster',
        p('M40 312Q36 200 74 178Q130 160 186 178Q226 200 222 312z', '#3c6e58', 'M150 160Q190 230 160 320H240V160z', 'M56 250Q54 206 78 190L88 194Q68 212 68 250z', 6),
        p('M104 172H158L148 250Q131 262 114 250z', '#f3ead2', 'M132 172H160V262H132z', '', 5), dot(131, 200, 5, '#e6b84a', 3.5), dot(131, 224, 5, '#e6b84a', 3.5),
        p('M84 90Q82 60 131 58Q182 60 180 96Q186 176 131 180Q78 176 84 90z', '#e9b48b', 'M150 60Q176 120 134 184H200V60z', 'M96 84Q104 72 118 70Q104 84 102 104Q94 96 96 84z', 6, .16),
        p('M84 128Q96 118 112 132Q131 122 150 132Q168 118 180 128Q178 190 131 196Q86 190 84 128z', '#d9d3c4', 'M140 118Q170 150 134 200H190V118z', 'M94 138Q100 134 106 140Q100 156 104 172Q92 160 94 138z', 6, .16),
        line('M116 148Q131 158 148 146', 5), p('M122 106Q132 96 142 106Q146 124 132 124Q118 124 122 106z', '#d9956d', '', '', 5),
        eye(108, 104), dot(158, 104, 17, '#cfe6ee', 5.5), eye(158, 105), line('M174 112Q186 140 176 188', 3.5, '#e6b84a'),
        line('M96 86Q106 78 116 86M148 80Q160 74 170 82', 6, '#b9b1a0'),
        p('M62 78Q66 34 131 30Q198 34 202 78Q196 88 131 84Q68 88 62 78z', '#7a2d55', 'M150 20Q170 60 150 96H210V20z', 'M78 66Q84 46 112 42Q96 52 92 68z', 6), p('M60 72Q131 88 204 72V86Q131 102 60 86z', '#e6b84a', 'M150 70H210V104H150z', '', 5),
        p('M182 60Q196 18 236 8Q232 44 200 70z', '#f3ead2', 'M236 8L200 70L214 66Q236 40 236 8z', '', 5), line('M190 64Q206 34 228 16', 3.5),
        # The little one on the shoulder.
        p('M14 196Q0 160 18 144Q14 122 34 116Q50 110 62 122L80 130Q86 138 78 144L62 146Q56 156 66 176Q72 190 60 200z', '#e08a2f', 'M50 110Q60 160 30 206H90V110z', 'M26 128Q34 120 42 122Q32 130 30 142z', 5.5),
        p('M16 188L2 178L14 172L4 158L18 158L12 144L24 142', '#7a2d55', '', '', 4.5), eye(48, 128), coin(70, 118, .3),
        wood(262, 58),
        coin(148, 232, .42), coin(150, 220, .42), coin(148, 208, .42), coin(196, 230, .46), coin(26, 232, .42), coin(28, 220, .42), coin(72, 236, .36),
        size=(260, 320))

# At her anvil, goggles up.
picture('Smith',
        at(24, 0, 1,
        p('M30 312Q22 200 74 182Q130 166 188 182Q238 200 230 312z', '#e7d6b8', 'M156 160Q200 230 170 320H250V160z', '', 6),
        p('M82 180L100 176L108 214H154L162 176L180 180L190 312H72z', '#7a4a26', 'M140 176Q170 240 150 316H200V176z', 'M88 228H94V300H84z', 6), line('M104 232H158V262H104z', 4.5, '#4f2d14'),
        p('M82 96Q82 58 131 56Q180 58 180 96Q182 168 131 180Q82 168 82 96z', '#a8693f', 'M150 60Q172 120 134 182H200V60z', 'M92 92Q96 76 108 72Q100 86 100 108Q92 104 92 92z', 6, .2),
        p('M74 122Q60 70 88 48Q104 26 140 30Q184 34 190 74Q196 98 186 126Q180 96 166 82Q130 92 96 80Q84 96 82 124z', '#c2452e', 'M150 24Q180 70 176 126H200V24z', 'M90 62Q104 42 128 40Q108 54 100 72z', 6),
        p('M168 40Q206 16 220 52Q230 86 208 116Q196 92 186 74z', '#c2452e', 'M200 30Q214 70 200 116H232V30z', '', 6), p('M168 44L186 40L190 62L174 66z', '#3f7fc4', '', '', 5),
        p('M78 66Q131 84 184 66V82Q131 98 78 82z', '#4a3a2c', '', '', 5), dot(108, 74, 17, '#9fd3e0', 6), dot(154, 74, 17, '#9fd3e0', 6), spot(102, 68, 5, '#fff', .8), spot(148, 68, 5, '#fff', .8),
        eye(112, 116), eye(152, 116), line('M100 104Q110 98 120 104M144 104Q154 98 164 104', 5, '#8f2f20'),
        p('M126 122Q132 116 138 122Q142 134 132 135Q122 134 126 122z', '#8f5630', '', '', 4.5), p('M114 146Q132 156 152 144Q150 162 132 163Q118 162 114 146z', '#fff', '', '', 5), spot(94, 136, 9, '#c2452e', .35, 11), spot(168, 136, 9, '#c2452e', .35, 11),
        line('M160 128L170 134', 4, '#5a321a'),
        # The hammer over her shoulder and the glowing iron in front.
        turn(-24, 40, 180, p('M30 96H44V270H30z', '#c98f58', 'M38 90H48V274H38z', '', 5.5), p('M4 60H72V104H4z', '#8d99a6', 'M4 84H76V108H4z', 'M10 66H66V71H10z', 6)),
        p('M34 214Q50 196 72 208Q86 222 76 238Q54 254 36 240Q26 228 34 214z', '#a8693f', 'M56 200H90V250H56z', '', 5.5), line('M40 220L58 214M42 230L62 224', 4),
        p('M96 262H222V282Q196 288 186 300V324H120V300Q108 290 96 284z', '#66727e', 'M96 278H226V326H96z', 'M102 266H216V271H102z', 6), spot(158, 254, 26, '#ffb13d', .35, 60),
        p('M112 250H206V262H112z', '#ffb13d', 'M112 258H206V266H112z', 'M116 252H202V255H116z', 5), spark(116, 230, 14, '#ffb13d'), spark(206, 226, 18, '#ffb13d'), spark(206, 226, 9, '#fff3b8'), spark(228, 246, 8, '#ffd35c'), spark(92, 246, 8, '#ffd35c')),
        size=(284, 320))


def main():
    wanted = sys.argv[1:] or list(pictures)
    os.makedirs(OUT, exist_ok=True)
    jobs = []
    for name in wanted:
        (w, h), body = pictures[name]
        # Room for lines that touch the edge, and lines that wobble a little, as if drawn by hand.
        pad = 6
        svg = (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{-pad} {-pad} {w+2*pad} {h+2*pad}" width="{w*2}" height="{h*2}">'
               f'<filter id="hand" x="-10%" y="-10%" width="120%" height="120%"><feTurbulence type="fractalNoise" baseFrequency="0.035" numOctaves="2" seed="7"/>'
               f'<feDisplacementMap in="SourceGraphic" scale="3.2" xChannelSelector="R" yChannelSelector="G"/></filter><g filter="url(#hand)">{body}</g></svg>')
        jobs.append({'svg': svg, 'w': w * 2, 'h': h * 2, 'file': os.path.join(OUT, name + '.png')})
    with tempfile.NamedTemporaryFile('w', suffix='.json', delete=False) as f:
        json.dump(jobs, f)
    code = '''const {chromium}=require('playwright');(async()=>{const b=await chromium.launch();const p=await b.newPage();
for(const j of JSON.parse(require('fs').readFileSync(process.argv[1]))){await p.setViewportSize({width:j.w,height:j.h});
await p.setContent('<body style="margin:0">'+j.svg);await p.screenshot({path:j.file,omitBackground:true});}await b.close();})()'''
    subprocess.run(['node', '-e', code, f.name], check=True)
    os.unlink(f.name)
    print(len(jobs), 'pictures')


if __name__ == '__main__':
    main()
