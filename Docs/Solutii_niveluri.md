# CodeBot – Soluțiile nivelurilor (pentru susținere)

> Acest fișier NU face parte din joc și nu este afișat jucătorului. Soluțiile sunt verificate automat:
> testul EditMode `LevelSolutionTests` (simulatorul logic) și testul PlayMode `SolutionWinsInRealScene`
> (scena reală, cu coliziuni și trigger-e Unity). Pot exista și alte soluții corecte.

Notație: `F` Înainte, `L` Stânga, `R` Dreapta, `J` Salt, `I` Interacțiune, `W` Așteaptă, `(…)xN` Repetă de N ori.

| Nr. | Nivel | Soluție (notație) | Blocuri | Pași executați | Limită |
|---|---|---|---|---|---|
| 1 | Primii pași | `F F F F` | 4 | 4 | – |
| 2 | Colțuri | `F F R F F L F F R F F L F F` | 14 | 14 | – |
| 3 | Celule de energie | `F F R F F R F L F F R F L F F L F F R R F F` | 22 | 22 | – |
| 4 | Poarta laboratorului | `F F R F F R F F R R F F F R I L F F F F F F` | 22 | 22 | – |
| 5 | Saltul | `F J F J F J R F F F R F F F J J F` | 17 | 17 | – |
| 6 | Podurile | `F F F F F F R I L F F F R F F F R F F F F F F F F F` | 26 | 26 | – |
| 7 | Livada de energie | `J L L J R J R J L J J L J R F J J J J F L L F J J F L F J J L J` | 32 | 32 | – |
| 8 | Ecluza | `F J F L L F J J J J R I R J L F L I R J L L F J R J R I L F J J` | 32 | 32 | – |
| 9 | Lasere | `F R F F R R F F R F F F F R F F R R F F R F F W W W F F F` | 29 | 29 | – |
| 10 | Bucla | `(F R F L)x5 F` | 6 | 21 | 6 |
| 11 | Sincronizare | `(F F F W)x4 F I R F F R (F F F W)x4 F` | 17 | 39 | 18 |
| 12 | Repornirea stației | `(F)x3 J J F J I R F J R J F J F J L I R J J F J` | 23 | 24 | 23 |

## Nivelul 1 – Primii pași

**Soluție:** Înainte Înainte Înainte Înainte

Blocuri: 4 · pași executați: 4

```
#######
#S...G#
#######
```

## Nivelul 2 – Colțuri

**Soluție:** Înainte Înainte Dreapta Înainte Înainte Stânga Înainte Înainte Dreapta Înainte Înainte Stânga Înainte Înainte

Blocuri: 14 · pași executați: 14

```
#########
#S..#####
###.#####
###...###
#####.###
#####..G#
#########
```

## Nivelul 3 – Celule de energie

**Soluție:** Înainte Înainte Dreapta Înainte Înainte Dreapta Înainte Stânga Înainte Înainte Dreapta Înainte Stânga Înainte Înainte Stânga Înainte Înainte Dreapta Dreapta Înainte Înainte

Blocuri: 22 · pași executați: 22

```
#########
#e..#..e#
#.#...#.#
#S..#e.G#
#########
```

## Nivelul 4 – Poarta laboratorului

**Soluție:** Înainte Înainte Dreapta Înainte Înainte Dreapta Înainte Înainte Dreapta Dreapta Înainte Înainte Înainte Dreapta Interacțiune Stânga Înainte Înainte Înainte Înainte Înainte Înainte

Blocuri: 22 · pași executați: 22

```
###########
#S...#....#
###.##.##.#
#e....A...G
####1######
```

## Nivelul 5 – Saltul

**Soluție:** Înainte Salt Înainte Salt Înainte Salt Dreapta Înainte Înainte Înainte Dreapta Înainte Înainte Înainte Salt Salt Înainte

Blocuri: 17 · pași executați: 17

```
~~~~~~~~~~~~
~S.~.e~..o.~
~~~~~~~~~~.~
~~~~~~~~~~.~
~~G.~.o....~
~~~~~~~~~~~~
```

## Nivelul 6 – Podurile

**Soluție:** Înainte Înainte Înainte Înainte Înainte Înainte Dreapta Interacțiune Stânga Înainte Înainte Înainte Dreapta Înainte Înainte Înainte Dreapta Înainte Înainte Înainte Înainte Înainte Înainte Înainte Înainte Înainte

Blocuri: 26 · pași executați: 26

```
~~~~~~~~~~~~~
~S..xx..e..~~
~~~~~~~1~~.~~
~~~~~~~~~~.~~
~G..XX.....~~
~~~~~~~~~~~~~
```

## Nivelul 7 – Livada de energie

**Soluție:** Salt Stânga Stânga Salt Dreapta Salt Dreapta Salt Stânga Salt Salt Stânga Salt Dreapta Înainte Salt Salt Salt Salt Înainte Stânga Stânga Înainte Salt Salt Înainte Stânga Înainte Salt Salt Stânga Salt

Blocuri: 32 · pași executați: 32

```
~~~~~~~~~~~~~~~
~S..#~~e.o..T~~
~.#.#~~~~~#.~~~
~e#.o..e~~~.~~~
~~~~~~~~~~~.~~~
~~~~~~~~~~~~~~~
~T..~.e#..~..G~
~~~~~~~~~~~~~~~
```

## Nivelul 8 – Ecluza

**Soluție:** Înainte Salt Înainte Stânga Stânga Înainte Salt Salt Salt Salt Dreapta Interacțiune Dreapta Salt Stânga Înainte Stânga Interacțiune Dreapta Salt Stânga Stânga Înainte Salt Dreapta Salt Dreapta Interacțiune Stânga Înainte Salt Salt

Blocuri: 32 · pași executați: 32

```
~~~~~~~~~~~~~~~~~
~e.o.Sxx...A.b.G~
~~~~~~~~Y12~~~~~~
~~~~~~~~Y~~~~~~~~
~~~~~~~~e~~~~~~~~
~~~~~~~~~~~~~~~~~
```

## Nivelul 9 – Lasere

**Soluție:** Înainte Dreapta Înainte Înainte Dreapta Dreapta Înainte Înainte Dreapta Înainte Înainte Înainte Înainte Dreapta Înainte Înainte Dreapta Dreapta Înainte Înainte Dreapta Înainte Înainte Așteaptă Așteaptă Așteaptă Înainte Înainte Înainte

Blocuri: 29 · pași executați: 29

```
#############
#S..L..M.L.G#
##.###.######
##e###e######
#############
```

## Nivelul 10 – Bucla

**Soluție:** Repetă { F Dreapta Înainte L } × 5 Înainte

Blocuri: 6 · pași executați: 21 · limită: 6

```
_________
_S.______
__.._____
___e.____
____..___
_____e.__
______.G_
_________
```

## Nivelul 11 – Sincronizare

**Soluție:** Repetă { F Înainte Înainte W } × 4 Înainte Interacțiune Dreapta Înainte Înainte Dreapta Repetă { F Înainte Înainte W } × 4 Înainte

Blocuri: 17 · pași executați: 39 · limită: 18

```
#################
#S..L..L..L..L.1#
##############.##
#G.e.A..M..M..e##
#################
```

## Nivelul 12 – Repornirea stației

**Soluție:** Repetă { F } × 3 Salt Salt Înainte Salt Interacțiune Dreapta Înainte Salt Dreapta Salt Înainte Salt Înainte Salt Stânga Interacțiune Dreapta Salt Salt Înainte Salt

Blocuri: 23 · pași executați: 24 · limită: 23

```
________________
_S..L..L..Le1___
___________X____
___________X____
_____T.o.e..____
________________
________________
_G.Me.B...T_____
________2_______
________________
```
