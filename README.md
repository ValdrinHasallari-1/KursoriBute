# Kursori i butë

Një kursor xhami për Windows 11: e thyen tekstin poshtë tij, anohet lehtë kur lëviz dhe shkrihet nga një figurë te tjetra. Maja rri gjithmonë te miu, pa vonesë.

![Dritarja e cilësimeve](pamja.png)

## Nisja

Nuk ka instalues dhe nuk shkarkohet asgjë: programi ndërtohet me kompajlerin që vjen me Windows-in.

```powershell
powershell -ExecutionPolicy Bypass -File nderto.ps1
.\KursoriBute.exe --instalo
```

`--instalo` e nis programin, e regjistron të niset bashkë me Windows-in dhe e mban ikonën pranë orës.

| Komanda | Çfarë bën |
|---|---|
| `KursoriBute.exe` | nis programin dhe hap cilësimet; nëse është i hapur, hap vetëm cilësimet |
| `KursoriBute.exe --heshtur` | nis programin pa dritare (kështu niset me Windows-in) |
| `KursoriBute.exe --hiqe` | nuk e nis më me Windows-in |
| `KursoriBute.exe --kthe` | kthen kursorin normal të Windows-it |

**Ctrl+Alt+F12** e mbyll programin në çdo çast dhe kthen kursorin normal.

## Cilësimet

Klikoni ikonën pranë orës.

- **Stili:** xham, xham i errët, me ngjyrë, neon, metal, i bardhë, i zi, ose kursori juaj i Windows-it.
- **Madhësia** e kursorit dhe, veçmas, e shenjave resize.
- **Mbushja, hija, lëkundja** dhe mënyra e lëvizjes.
- **Nisja me Windows-in** dhe **ikona pranë orës**.

Ruhen te `KursoriBute.txt` pranë programit.

## Si punon

- `KursoriBute.cs`: nisja, fshehja e kursorit të sistemit dhe filli që vizaton çdo kuadër.
- `Figurat.cs`: figurat si largësi nga buza, prandaj janë të mprehta në çdo madhësi dhe shkrihen te njëra-tjetra.
- `Xhami.cs`: thyerja e dritës, stilet dhe leximi i ekranit poshtë kursorit.
- `Njohja.cs`: njeh nga pamja kursorët që Chrome, Edge, Excel, Explorer e të tjerë i sjellin vetë. Shembujt krijohen me `vegla/gjenero-njohjen.ps1`.
- `Cilesimet.cs`: dritarja, ikona dhe nisja me Windows-in.

Miu i vërtetë nuk preket: klikimet bien gjithmonë aty ku është ai. Programi nuk përdor internet, nuk lexon tastierën (veç shkurtores) dhe nuk kërkon administrator. Copat e ekranit që lexohen për xhamin mbeten vetëm në memorie.

Një proces i dytë, "roja", e kthen kursorin normal nëse programi mbyllet papritur.

## Kufizime

- Stilet e xhamit nuk duken në foto të ekranit dhe në ndarjen e ekranit, nëse nuk e ndizni te cilësimet. Stilet e plota duken gjithmonë.
- Mbi menynë Start, Task View dhe ekranin e kyçjes shihet kursori normal.
- Kursorët e panjohur (lojëra, mjete vizatimi) mbeten siç i ka programi i tyre.
