# STOCKI

SaaS sistema pradedantiesiems investuotojams: naujienos apie organizacijos sekamas įmones
analizuojamos AI (santrauka, tonas, svarbos balas). Sistema skirta keliems klientams (organizacijoms).

- `kursinio-darbo-1-dalis.docx` – kursinio darbo I dalies aprašas
- [`Prototipas/`](Prototipas/) – sistemos kodas (C#, ASP.NET Core, SQLite, Docker)
  - Paleidimas, vartotojai ir demonstravimo žingsniai: [Prototipas/README.md](Prototipas/README.md)
  - Paleidimas viena komanda (iš `Prototipas`): `docker compose up --build` → http://localhost:8080
- Dokumentacija:
  - [Kodo paaiškinimas](Prototipas/docs/PAAISKINIMAS.md)
  - [Medžiaga architektūros dokumentui](Prototipas/docs/architektura-medziaga.md)
  - [Kokybės atributas ir pasiekiamumo bandymas](Prototipas/docs/kokybes-atributas.md)
  - [AI atsakymų kokybės vertinimas](Prototipas/docs/ai-ivertinimas.md)
- [`render.yaml`](render.yaml) – pakartojamas diegimas debesyje (Render)
