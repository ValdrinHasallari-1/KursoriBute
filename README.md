# Kursori i butë

Një kursor xhami për Windows 11: e thyen tekstin poshtë tij, anohet lehtë kur lëviz dhe shkrihet nga një figurë te tjetra. Maja rri gjithmonë te miu, pa vonesë.

![Dritarja e cilësimeve](pamja.png)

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

- **Stili:** xham, xham i errët, me ngjyrë, neon, metal, i bardhë, i zi, ose kursori juaj i Windows-it.
- **Madhësia** e kursorit dhe, veçmas, e shenjave resize.
- **Mbushja, hija, lëkundja** dhe mënyra e lëvizjes.
- **Nisja me Windows-in** dhe **ikona pranë orës**.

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
- `Cilesimet.cs`: dritarja, ikona dhe nisja me Windows-in.

Miu i vërtetë nuk preket: klikimet bien gjithmonë aty ku është ai. Programi nuk përdor internet, nuk lexon tastierën (veç shkurtores) dhe nuk kërkon administrator. Copat e ekranit që lexohen për xhamin mbeten vetëm në memorie.

Një proces i dytë, "roja", e kthen kursorin normal nëse programi mbyllet papritur.

## Kufizime

- Stilet e xhamit nuk duken në foto të ekranit dhe në ndarjen e ekranit, nëse nuk e ndizni te cilësimet. Stilet e plota duken gjithmonë.
- Mbi menynë Start, Task View dhe ekranin e kyçjes shihet kursori normal.
- Kursorët e panjohur (lojëra, mjete vizatimi) mbeten siç i ka programi i tyre.
