# Kursori i butë

Një kursor xhami për Windows 11: e thyen tekstin poshtë tij, anohet lehtë kur lëviz dhe shkrihet nga një figurë te tjetra. Maja rri gjithmonë te miu, pa vonesë. Po deshët, edhe desktopi merr jetë: bie borë, një fëmijë ndërton dordolecin, dhe ju mund t'i gjuani me topa bore. Mund edhe të luftoni me shokë në rrjet, deri në katër veta: me anije, me topa bore ose me hark.

![Dritarja e cilësimeve](pamja.png)

![Skenat e desktopit](pamja-desktopi.png)

## Instalimi

Duhet Windows 11 (64-bit). Nuk duhet llogari, regjistrim në internet apo administrator.

1. Shkarkoni kodin: butoni **Code** lart në këtë faqe, pastaj **Download ZIP**. Me git: `git clone https://github.com/ValdrinHasallari-1/KursoriBute.git`
2. Nxirreni ZIP-in në një dosje ku do të mbetet, p.sh. `C:\Programe\KursoriBute`. Mos e nisni nga brenda ZIP-it dhe mos e lini te Downloads: programi niset gjithmonë nga kjo dosje.
3. Klikoni dy herë **`instalo.cmd`**. Nëse Windows-i paralajmëron, klikoni **More info**, pastaj **Run anyway**. Paralajmërimi del për çdo skedar të shkarkuar pa nënshkrim; kodin mund ta lexoni më parë.

Pas pak sekondash kursori ndryshon dhe hapet dritarja e cilësimeve. Programi tani niset vetë bashkë me Windows-in dhe ikona rri pranë orës.

`instalo.cmd` e ndërton programin në kompjuterin tuaj, me kompajlerin që vjen me Windows-in, prandaj nuk shkarkohet asnjë program i gatshëm.

### Përditësimi

Shkarkoni ZIP-in e ri, nxirreni mbi të njëjtën dosje dhe klikoni sërish `instalo.cmd`. Cilësimet ruhen.

### Heqja

Klikoni dy herë **`hiqe.cmd`**, pastaj fshini dosjen.

### Nëse diçka nuk shkon

| Problemi | Zgjidhja |
|---|---|
| Kursori nuk duket ose pengon | **Ctrl+Alt+F12** e kthen menjëherë kursorin normal; e njëjta shkurtore e nis përsëri |
| Kursori normal nuk u kthye | `KursoriBute.exe --kthe` |
| Nuk e gjej ikonën | shikoni te shigjeta **^** pranë orës, ose hapeni sërish `KursoriBute.exe`: hap cilësimet |
| Nuk niset me Windows-in | cilësimet → **Nise bashkë me Windows-in**. Nëse e keni zhvendosur dosjen, klikoni sërish `instalo.cmd` |

## Cilësimet

Klikoni ikonën pranë orës. Kur e mbyllni dritaren, kursori vazhdon të punojë në prapavijë. Për ta mbyllur krejt: klik i djathtë te ikona → **Dil krejt nga programi**.

Dritarja ka gjashtë skeda:

**Kursori**
- **Stili:** xham, xham i errët, me ngjyrë, neon, metal, i bardhë, i zi, ose kursori juaj i Windows-it.
- **Madhësia** e kursorit dhe, veçmas, e shenjave resize; **mbushja, hija, lëkundja** dhe mënyra e lëvizjes.

**Animacionet**
- **Çfarë del rreth kursorit:** ujë, valë, shkëndija, dritë, borë ose tym. "Sipas modit" e zgjedh vetë nga stili.
- **Kur del:** kur klikoni, kur e lëvizni miun shpejt, kur rrotulloni rrotën. Fuqia caktohet veçmas.
- **Rrota e miut:** kursori kthehet në një rrotë të vogël që tregon drejtimin, ose vetëm hidhet lehtë. Me Ctrl tregon zmadhimin.

**Desktopi** (në fillim i fikur)
- Animacion mbi sfondin tuaj, prapa ikonave: borë, petale, xixëllonja, gjethe, shi ose fishekzjarre, ose sipas stinës.
- Sasia, madhësia, shpejtësia, era dhe dukshmëria.
- Me disa ekrane krah njëri-tjetrit, skena është një e vetme: fëmija, makina, anija dhe topat kalojnë nga një ekran te tjetri. Dordoleci rri te ekrani kryesor.
- Ndalet vetë në çdo ekran që e mbulojnë dritaret.
- **Luaj me miun:** skena i përgjigjet miut kur ai është mbi desktop:

| Skena | Çfarë bën miu |
|---|---|
| Borë | duke kaluar e shtyn borën; shtypeni mbi borë dhe tërhiqeni: mblidhet një top që rritet. Lëshojeni butë dhe rri, tre topa njëri mbi tjetrin bëhen dordolec; hidheni fort dhe thyhet |
| Petale | mbajeni shtypur mbi kopsht: lulet ujiten; kaloni mbi një lule të rritur: hapet; te toka mbushni dorën me petale dhe hidhini |
| Xixëllonja | i afrohen miut; mbajeni shtypur dhe mblidhen, lëshojeni dhe ikin; te bari merrni një top drite dhe hidheni |
| Gjethe | kaloni mbi to: fluturojnë dhe bien më tej; shtypeni dhe tërhiqeni: mblidhet një grusht për t'u hedhur |
| Shi | uji bën valë dhe spërkat; kapni një peshk me dorë dhe hidheni në anije, ose merrni ujë dhe hidheni |
| Fishekzjarre | klikoni: raketa shpërthen aty |

- **Kush goditet, flet:** një top i fortë e rrëzon fëmijën; dy a tre topa e prishin dordolecin, dhe fëmija vjen ta ndërtojë prapë. Makina, iriqi, varka, anija dhe flutura ndalen ose tremben. Secili thotë diçka shqip në një flluskë.

**Stinët dhe ngjarjet**
- Cila skenë del në secilën stinë, dhe sa shpesh vijnë ngjarjet.
- Çdo ngjarje ndizet a fiket veçmas:

| Skena | Çfarë ndodh |
|---|---|
| Borë | një fëmijë rrokullis topat, ndërton dordolecin dhe e vesh; bora e mbulon; vjen makina dhe e largon; herë luhet me topa bore, herë del dielli dhe e shkrin |
| Petale | fëmija i ujit lulet, flutura i hap, në fund mblidhen në buqetë |
| Xixëllonja | fëmija i mbledh në kavanoz dhe i lëshon; kalon iriqi me fener |
| Gjethe | fëmija i mbledh me grabujë dhe hidhet në grumbull; iriqi i shpërndan |
| Shi | uji ngrihet dhe vijnë peshqit; fëmija del me anije dhe peshkon (herë peshk, herë një çizme); me çadër kërcen në pellgje; kalon varka prej letre |
| Fishekzjarre | shkëndijat shkruajnë urimin e Vitit të Ri |

**Me shokë** (në fillim e fikur)
- Lufto me shokë në të njëjtin rrjet (shtëpi, zyrë ose VPN), 2 deri në 4 veta në një dhomë, secili në ekranin e vet. Është luftë nga larg: të tjerët janë jashtë ekranit tuaj, disa para e disa mbrapa jush, rreth 130 deri 260 metra larg dhe kurrë dy bashkë. Çka gjuajnë ata vjen nga ana e tyre, dhe çka gjuani ju del andej. Te buza rri shenja e secilit, me emër, shigjetë, zemra dhe largësinë në metra; pas çdo gjuajtjeje tregon edhe sa shkurt ose gjatë ra. Kush i humb pesë zemrat, pret raundin tjetër; fiton kush mbetet i fundit në këmbë.
- **Kush të goditi:** secili lojtar ka ngjyrën e vet, të njëjtë në çdo ekran. Paralajmërimi thotë kush gjuajti, mbi lojtarin tuaj shkruan kush ju goditi, dhe kur bini shkruan me të madhe kush ju rrëzoi. Lart shihen edhe goditjet mes të tjerëve.
- **Armët:** anije me top (në shi), topa bore, ose hark e shigjeta me ventuzë (në gjethe). E zgjedh ai që fton.
- **Si lidheni:** njëri klikon **Krijo ftesën dhe kopjoje** dhe ua dërgon shokëve; secili prej tyre e ngjit të njëjtin kod te fusha **Më ftuan** dhe klikon **Hyr në lojë**. Mund të hyni edhe kur loja ka nisur. Kur del një mysafir, të tjerët vazhdojnë; kur e ndal ai që ftoi, mbyllet dhoma. Të gjithë duhet të kenë të njëjtin version (5.6 ose më të ri).
- **Me mi:** shigjeta ndjek miun: lart e poshtë ndërron këndi, dhe sa më larg lojtarit ta çoni miun, aq më fort gjuan. Numri tregon sa metra larg bie topi; krahasojeni me largësinë e atij që doni ta goditni (vetë shenja me emër tregon vetëm anën, nuk është cak) dhe klikoni kudo në desktop (jo mbi ikona). Lojtari kthehet nga miu, majtas ose djathtas. Për të ecur, çojeni miun afër tokës.
- **Kamera:** rrëshqet pas çdo topi tuaj, edhe kur gaboni: tregon ku ra dhe pastaj shokun, që të shihni sa gabuat. Kthehet vetë, ose menjëherë kur klikoni. Secili ka kamerën e vet: gjuajtjet e shokut nuk e lëvizin tuajën.
- **Kur goditen:** fëmija me topa bore rrëzohet, ngrihet dhe nervozohet; harkëtarit i ngjitet shigjeta në ballë derisa e shkul; kapiteni kërcen nga nervozizmi kurse anija nxjerr tym.
- **Paralajmërimi:** kur ju vjen një top, një shenjë në tokë tregon ku bie (e kuqe kur ju zë, e verdhë kur jo) dhe mbi luftëtarin shkruan nga të lëvizni.
- **Me taste:** klikoni një herë në desktop. ← → lëvizin, ↑ ↓ shenjojnë; mbajeni shtypur Space dhe lëshojeni për të gjuajtur.

**Të përgjithshme**
- **Nisja me Windows-in**, **ikona pranë orës**, xhami në foto të ekranit, dhe ndalimi i desktopit kur laptopi punon me bateri (loja me shokë vazhdon edhe atëherë).
- **Kursori i zakonshëm kur dikush lidhet nga larg** (në fillim i ndezur): TeamViewer dhe programet si ai dërgojnë vetëm kursorin e Windows-it, ndaj pa këtë miu nuk do të dukej te kompjuteri tjetër. Kur mbaron lidhja, kursori i butë kthehet vetë.

Ruhen te `KursoriBute.txt` pranë programit.

## Komandat

| Komanda | Çfarë bën |
|---|---|
| `KursoriBute.exe` | nis programin dhe hap cilësimet; nëse është i hapur, hap vetëm cilësimet |
| `KursoriBute.exe --instalo` | si më sipër, dhe e regjistron të niset me Windows-in |
| `KursoriBute.exe --heshtur` | nis programin pa dritare (kështu niset me Windows-in) |
| `KursoriBute.exe --mbyll` | mbyll programin e hapur |
| `KursoriBute.exe --hiqe` | nuk e nis më me Windows-in |
| `KursoriBute.exe --kthe` | kthen kursorin normal të Windows-it |

## Si punon

- `KursoriBute.cs`: nisja, fshehja e kursorit të sistemit dhe filli që vizaton çdo kuadër.
- `Figurat.cs`: figurat si largësi nga buza, prandaj janë të mprehta në çdo madhësi dhe shkrihen te njëra-tjetra.
- `Xhami.cs`: thyerja e dritës, stilet dhe leximi i ekranit poshtë kursorit.
- `Njohja.cs`: njeh nga pamja kursorët (resize, drag and drop, lëvizja e faqes) që Chrome, Edge, Excel, Explorer e të tjerë i sjellin vetë. Shembujt krijohen me `vegla/gjenero-njohjen.ps1`.
- `Efektet.cs`: uji, shkëndijat dhe efektet e tjera rreth kursorit, në dritare të vetën që të mos e vonojnë.
- `Desktopi.cs`: skenat e desktopit dhe dritarja mes sfondit dhe ikonave.
- `Ngjarjet.cs`: çka mblidhet poshtë, dordoleci, makina, iriqi, varka, lulet dhe urimi.
- `Veprimet.cs`: fëmija dhe çdo gjë që bën.
- `Peshkimi.cs`: anija dhe peshqit.
- `Miu.cs`: loja me miun në desktop.
- `Ekrani.cs`: vizatimi me kartën grafike (Direct3D 11). Nëse karta nuk punon, ekranet i kopjon vetë Windows-i, më ngadalë.
- `Lufta.cs`: lufta me shokë: anijet, topat e borës, harku dhe rezultati.
- `Larg.cs`: njeh kur dikush është lidhur me TeamViewer, Remote Desktop ose program tjetër.
- `Lidhja.cs`: lidhja TCP mes lojtarëve, dhoma, ftesa dhe vula e mesazheve.
- `Fjalet.cs`: rrëzimi, prishja e dordolecit dhe fjalët që thonë. Fjalët e reja shtohen në listat në fillim të skedarit.
- `Cilesimet.cs`: dritarja, ikona dhe nisja me Windows-in.

Miu i vërtetë nuk preket: klikimet bien gjithmonë aty ku është ai. I vetmi përjashtim është loja në desktop: mbi borën, ujin, tokën ose figurat, larg ikonave, shtypja merr topin ose prek figurën, në vend që të hapë drejtkëndëshin e zgjedhjes. Programi nuk përdor internet dhe nuk kërkon administrator. Nga tastiera merr vetëm shkurtoren; gjatë lojës me shokë edhe katër shigjetat dhe Space, dhe vetëm kur desktopi është dritarja aktive. Copat e ekranit që lexohen për xhamin mbeten vetëm në memorie.

Rrjeti përdoret vetëm për lojën me shokë, dhe vetëm pasi e nisni vetë. Porta TCP 47826 hapet vetëm në rrjetin që zgjidhni, sa kohë ka ftesë, dhe pranon vetëm adresa të rrjetit lokal ose VPN. Ftesa mban adresën dhe një sekret të rastit; pa të nuk lidhet askush. Çdo mesazh ka vulën e vet, por nuk fshihet: kush e përgjon rrjetin tuaj mund të shohë emrin dhe lëvizjet. Të tjerëve u shkojnë vetëm emri dhe loja, përmes kompjuterit që ftoi.

Një proces i dytë, "roja", e kthen kursorin normal nëse programi mbyllet papritur.

## Kufizime

- Stilet e xhamit nuk duken në foto të ekranit dhe në ndarjen e ekranit, nëse nuk e ndizni te cilësimet. Stilet e plota duken gjithmonë.
- Animacioni i rrotës punon me mi; prekja me dy gishta në touchpad mund të mos e ndezë.
- Animacioni i desktopit është provuar në Windows 11 të ri (24H2 e më vonë); për Windows 10 dhe 11 më të vjetër është provuar vetëm me një kopje të dritareve të tyre. Nëse nuk duket, arsyeja shkruhet poshtë te skeda **Desktopi**.
- TeamViewer dhe Remote Desktop njihen menjëherë. Programet e tjera njihen nga lëvizjet që dërgojnë, por jo në kompjuterë me touchpad ose ekran me prekje: atje ndaleni kursorin me Ctrl+Alt+F12.
- Animacioni i desktopit harxhon pak procesor sa kohë desktopi duket.
- Loja me shokë është për më së shumti katër veta. Nëse nuk lidheni, zakonisht e ndal muri mbrojtës (firewall): lejojeni `KursoriBute.exe` në rrjetet private te kompjuteri që fton.
- Mbi menynë Start, Task View dhe ekranin e kyçjes shihet kursori normal.
- Kursorët e panjohur (lojëra, mjete vizatimi) mbeten siç i ka programi i tyre.
