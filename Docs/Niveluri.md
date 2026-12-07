# CodeBot – Descrierea nivelurilor

Fișier generat de `Tools/make_level_docs.py` din `Tools/levels.json`. Soluțiile sunt în `Solutii_niveluri.md` (separat, pentru susținere).

Legendă hartă: `S` start, `G` destinație, `.` podea, `#` zid/obstacol înalt, `_` gol, `~` apă, `e` celulă de energie, `o` obstacol jos (se poate sări peste el), `1 2 3` console, `A B C` porți închise (`a b c` deschise), `X Y Z` poduri retrase (`x y z` extinse), `L M N` lasere, `T U` teleportoare (perechi). Litera grupului leagă consola de mecanisme: 1→A/X, 2→B/Y, 3→C/Z.

## Nivelul 1 – Primii pași

- **Zonă:** Zona 1 – Laboratorul
- **Obiectiv:** Du robotul pe platforma de destinație.
- **Orientare inițială:** est (dreapta)
- **Comenzi disponibile:** Înainte (noi: Înainte)
- **Celule de energie necesare:** 0
- **Limită de blocuri:** fără limită
- **Lasere:** –
- **Condiție de câștig:** robotul se oprește pe destinație după ce a colectat toate celulele de energie, fără să cadă și fără să atingă un laser activ.
- **Prezentare în joc:** Bine ai venit în stația de cercetare! Robotul CodeBot nu se conduce direct – îl programezi. Apasă „Înainte” de câte ori este nevoie, apoi „Execută”. Robotul urmează comenzile în ordine. Dacă greșește, corectezi programul și încerci din nou.
- **Indiciu (buton „Indiciu”):** Numără celulele dintre robot și destinație.

```
#######
#S...G#
#######
```

## Nivelul 2 – Colțuri

- **Zonă:** Zona 1 – Laboratorul
- **Obiectiv:** Ajunge la destinație pe coridorul cu cotituri.
- **Orientare inițială:** est (dreapta)
- **Comenzi disponibile:** Înainte, Stânga, Dreapta (noi: Stânga, Dreapta)
- **Celule de energie necesare:** 0
- **Limită de blocuri:** fără limită
- **Lasere:** –
- **Condiție de câștig:** robotul se oprește pe destinație după ce a colectat toate celulele de energie, fără să cadă și fără să atingă un laser activ.
- **Prezentare în joc:** Comenzi noi: „Stânga” și „Dreapta” rotesc robotul pe loc cu 90°, fără să-l mute. Rotirea este relativă la direcția robotului – uită-te încotro privesc ochii lui și săgeata de sub el.
- **Indiciu (buton „Indiciu”):** După fiecare rotire, robotul are nevoie de „Înainte” ca să se deplaseze.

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

- **Zonă:** Zona 1 – Laboratorul
- **Obiectiv:** Colectează toate cele 3 celule de energie, apoi mergi la destinație.
- **Orientare inițială:** nord (sus pe hartă)
- **Comenzi disponibile:** Înainte, Stânga, Dreapta
- **Celule de energie necesare:** 3
- **Limită de blocuri:** fără limită
- **Lasere:** –
- **Condiție de câștig:** robotul se oprește pe destinație după ce a colectat toate celulele de energie, fără să cadă și fără să atingă un laser activ.
- **Prezentare în joc:** Destinația se activează doar după ce robotul a colectat toate celulele de energie. O celulă se colectează când robotul se oprește pe ea. Dacă ajunge la destinație prea devreme, robotul trece mai departe fără să câștige.
- **Indiciu (buton „Indiciu”):** Planifică un traseu care trece prin toate celulele înainte de destinație. O întoarcere completă înseamnă două rotiri.

```
#########
#e..#..e#
#.#...#.#
#S..#e.G#
#########
```

## Nivelul 4 – Poarta laboratorului

- **Zonă:** Zona 1 – Laboratorul
- **Obiectiv:** Deschide poarta cu consola, colectează celula și ajunge la destinație.
- **Orientare inițială:** est (dreapta)
- **Comenzi disponibile:** Înainte, Stânga, Dreapta, Interacțiune (noi: Interacțiune)
- **Celule de energie necesare:** 1
- **Limită de blocuri:** fără limită
- **Lasere:** –
- **Condiție de câștig:** robotul se oprește pe destinație după ce a colectat toate celulele de energie, fără să cadă și fără să atingă un laser activ.
- **Prezentare în joc:** Comandă nouă: „Interacțiune”. Robotul activează consola aflată exact în fața lui. Consola cu numărul 1 comută toate mecanismele din grupul 1 – aici, poarta portocalie. Porțile închise blochează robotul.
- **Indiciu (buton „Indiciu”):** Robotul trebuie să stea lângă consolă și să privească spre ea.

```
###########
#S...#....#
###.##.##.#
#e....A...G
####1######
```

## Nivelul 5 – Saltul

- **Zonă:** Zona 2 – Grădina tehnologică
- **Obiectiv:** Traversează insulele grădinii și colectează celula de energie.
- **Orientare inițială:** est (dreapta)
- **Comenzi disponibile:** Înainte, Stânga, Dreapta, Salt (noi: Salt)
- **Celule de energie necesare:** 1
- **Limită de blocuri:** fără limită
- **Lasere:** –
- **Condiție de câștig:** robotul se oprește pe destinație după ce a colectat toate celulele de energie, fără să cadă și fără să atingă un laser activ.
- **Prezentare în joc:** Comandă nouă: „Salt”. Robotul sare peste celula din față și aterizează două celule mai departe. Poți sări peste apă îngustă și peste pietre, dar nu peste copaci sau ziduri. Canalele late de două celule nu pot fi sărite.
- **Indiciu (buton „Indiciu”):** Înainte de salt, verifică ce se află la două celule în fața robotului: dacă acolo este apă, robotul cade.

```
~~~~~~~~~~~~
~S.~.e~..o.~
~~~~~~~~~~.~
~~~~~~~~~~.~
~~G.~.o....~
~~~~~~~~~~~~
```

## Nivelul 6 – Podurile

- **Zonă:** Zona 2 – Grădina tehnologică
- **Obiectiv:** Extinde podul cu ajutorul consolei și ajunge la destinație.
- **Orientare inițială:** est (dreapta)
- **Comenzi disponibile:** Înainte, Stânga, Dreapta, Salt, Interacțiune
- **Celule de energie necesare:** 1
- **Limită de blocuri:** fără limită
- **Lasere:** –
- **Condiție de câștig:** robotul se oprește pe destinație după ce a colectat toate celulele de energie, fără să cadă și fără să atingă un laser activ.
- **Prezentare în joc:** Podurile se extind sau se retrag când activezi consola grupului lor. Atenție: aceeași consolă poate extinde un pod și îl poate retrage pe altul! Un pod retras înseamnă apă – robotul cade.
- **Indiciu (buton „Indiciu”):** Ce se întâmplă cu podul pe care tocmai l-ai traversat după ce folosești consola?

```
~~~~~~~~~~~~~
~S..xx..e..~~
~~~~~~~1~~.~~
~~~~~~~~~~.~~
~G..XX.....~~
~~~~~~~~~~~~~
```

## Nivelul 7 – Livada de energie

- **Zonă:** Zona 2 – Grădina tehnologică
- **Obiectiv:** Colectează cele 4 celule de energie din livadă și ajunge la destinație.
- **Orientare inițială:** sud (jos)
- **Comenzi disponibile:** Înainte, Stânga, Dreapta, Salt, Interacțiune
- **Celule de energie necesare:** 4
- **Limită de blocuri:** fără limită
- **Lasere:** –
- **Condiție de câștig:** robotul se oprește pe destinație după ce a colectat toate celulele de energie, fără să cadă și fără să atingă un laser activ.
- **Prezentare în joc:** Teleportoarele (platformele violet) mută instantaneu robotul pe teleportorul pereche când robotul ajunge pe ele cu „Înainte” sau „Salt”. Direcția robotului rămâne aceeași. Copacii blochează și mersul, și saltul.
- **Indiciu (buton „Indiciu”):** Alege ordinea în care colectezi celulele. Teleportorul scurtează mult drumul spre partea de jos a livezii.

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

- **Zonă:** Zona 2 – Grădina tehnologică
- **Obiectiv:** Colectează ambele celule și deschide drumul spre destinație.
- **Orientare inițială:** vest (stânga)
- **Comenzi disponibile:** Înainte, Stânga, Dreapta, Salt, Interacțiune
- **Celule de energie necesare:** 2
- **Limită de blocuri:** fără limită
- **Lasere:** –
- **Condiție de câștig:** robotul se oprește pe destinație după ce a colectat toate celulele de energie, fără să cadă și fără să atingă un laser activ.
- **Prezentare în joc:** Două console, două grupuri. Consola 1 deschide poarta A, dar retrage podul de lângă start. Consola 2 extinde podul spre insula de jos, dar închide poarta b. Ordinea activărilor contează, iar o consolă poate fi folosită de mai multe ori.
- **Indiciu (buton „Indiciu”):** O consolă se poate activa din orice celulă vecină, dacă robotul privește spre ea.

```
~~~~~~~~~~~~~~~~~
~e.o.Sxx...A.b.G~
~~~~~~~~Y12~~~~~~
~~~~~~~~Y~~~~~~~~
~~~~~~~~e~~~~~~~~
~~~~~~~~~~~~~~~~~
```

## Nivelul 9 – Lasere

- **Zonă:** Zona 3 – Centrala
- **Obiectiv:** Colectează celulele din nișe și treci printre lasere până la destinație.
- **Orientare inițială:** est (dreapta)
- **Comenzi disponibile:** Înainte, Stânga, Dreapta, Așteaptă (noi: Așteaptă)
- **Celule de energie necesare:** 2
- **Limită de blocuri:** fără limită
- **Lasere:** L: perioadă 4, activ 2 pas(i), decalaj 0; M: perioadă 3, activ 1 pas(i), decalaj 1
- **Condiție de câștig:** robotul se oprește pe destinație după ce a colectat toate celulele de energie, fără să cadă și fără să atingă un laser activ.
- **Prezentare în joc:** Comandă nouă: „Așteaptă” – robotul stă pe loc un pas. Laserele au un ritm fix și își schimbă starea după fiecare pas. Portocaliu înseamnă „se aprinde după pasul următor”. Robotul nu are voie să intre într-un laser aprins și nici să rămână pe o celulă unde laserul se aprinde. Bara „Ritm lasere” arată starea laserelor la pașii următori. În centrală, propulsia pentru salt este oprită.
- **Indiciu (buton „Indiciu”):** Numără pașii: bara de ritm îți arată la ce pas laserul este stins.

```
#############
#S..L..M.L.G#
##.###.######
##e###e######
#############
```

## Nivelul 10 – Bucla

- **Zonă:** Zona 3 – Centrala
- **Obiectiv:** Coboară scara de platforme folosind cel mult 6 blocuri.
- **Orientare inițială:** est (dreapta)
- **Comenzi disponibile:** Înainte, Stânga, Dreapta, Salt, Interacțiune, Așteaptă, Repetă (noi: Repetă)
- **Celule de energie necesare:** 2
- **Limită de blocuri:** 6
- **Lasere:** –
- **Condiție de câștig:** robotul se oprește pe destinație după ce a colectat toate celulele de energie, fără să cadă și fără să atingă un laser activ.
- **Prezentare în joc:** Comandă nouă: „Repetă”. Pune blocul „Repetă”, apoi comenzile care se repetă, apoi „Sfârșit repetare”. Alege numărul de repetări (2–5) cu butoanele – și +. Un grup „Repetă” se numără ca un singur bloc, la care se adaugă comenzile din interior. Nu poți pune un „Repetă” în alt „Repetă”.
- **Indiciu (buton „Indiciu”):** Găsește mișcarea care te duce de pe o treaptă pe următoarea.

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

- **Zonă:** Zona 3 – Centrala
- **Obiectiv:** Activează consola de la capătul coridorului și întoarce-te la destinație (cel mult 18 blocuri).
- **Orientare inițială:** est (dreapta)
- **Comenzi disponibile:** Înainte, Stânga, Dreapta, Interacțiune, Așteaptă, Repetă
- **Celule de energie necesare:** 2
- **Limită de blocuri:** 18
- **Lasere:** L: perioadă 4, activ 1 pas(i), decalaj 3; M: perioadă 4, activ 1 pas(i), decalaj 1
- **Condiție de câștig:** robotul se oprește pe destinație după ce a colectat toate celulele de energie, fără să cadă și fără să atingă un laser activ.
- **Prezentare în joc:** Laserele din coridoare au același ritm. Dacă găsești un grup de comenzi care durează exact cât un ciclu al laserelor, îl poți repeta în siguranță. Propulsia pentru salt este oprită și aici.
- **Indiciu (buton „Indiciu”):** Ciclul laserelor are 4 pași. Câte celule poți avansa într-un ciclu fără să fii lovit?

```
#################
#S..L..L..L..L.1#
##############.##
#G.e.A..M..M..e##
#################
```

## Nivelul 12 – Repornirea stației

- **Zonă:** Zona 3 – Centrala
- **Obiectiv:** Colectează cele 3 nuclee de energie, folosește podul și teleportorul și repornește stația (cel mult 23 de blocuri).
- **Orientare inițială:** est (dreapta)
- **Comenzi disponibile:** Înainte, Stânga, Dreapta, Salt, Interacțiune, Așteaptă, Repetă
- **Celule de energie necesare:** 3
- **Limită de blocuri:** 23
- **Lasere:** L: perioadă 4, activ 1 pas(i), decalaj 3; M: perioadă 3, activ 1 pas(i), decalaj 0
- **Condiție de câștig:** robotul se oprește pe destinație după ce a colectat toate celulele de energie, fără să cadă și fără să atingă un laser activ.
- **Prezentare în joc:** Ultima provocare: toate mecanismele stației într-un singur program. Planifică pe bucăți: coridorul cu lasere, podul, teleportorul, poarta și laserul de la final.
- **Indiciu (buton „Indiciu”):** „Repetă” poate scurta orice secvență de comenzi identice, nu doar mersul înainte.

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
