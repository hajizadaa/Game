using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Diagnostics;

namespace SpaceInvaders
{
    class Program
    {
        static void Main(string[] args)
        {
            // Terminal encoding ve buffer ayarları
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            
            Console.CursorVisible = false;
            Console.Title = "Space Invaders";
            
            var game = new Game();
            game.Run();
        }
    }

    // Ana Oyun Sınıfı
    class Game
    {
        private const int WIDTH = 80;
        private const int HEIGHT = 30;
        private int score = 0;
        private int level = 1;
        private int lives = 3;
        private bool gameOver = false;
        private bool paused = false;
        
        private Player player = null!;
        private List<Enemy> enemies = null!;
        private List<Bullet> bullets = null!;
        private List<EnemyBullet> enemyBullets = null!;
        private List<PowerUp> powerUps = null!;
        private Random random = new Random();
        
        public void Run()
        {
            Initialize();
            
            DateTime lastUpdate = DateTime.Now;
            DateTime lastEnemyMove = DateTime.Now;
            DateTime lastEnemyShot = DateTime.Now;
            DateTime lastPlayerShot = DateTime.Now;
            
            // Ana oyun döngüsü
            while (!gameOver && lives > 0)
            {
                DateTime currentTime = DateTime.Now;
                
                // Menü kontrolü
                if (paused)
                {
                    ShowPauseMenu();
                    // Pause durumunda sadece ESC ve Q tuşlarını dinle
                    if (Console.KeyAvailable)
                    {
                        var key = Console.ReadKey(true);
                        if (key.Key == ConsoleKey.Escape)
                        {
                            paused = false;
                        }
                        else if (key.Key == ConsoleKey.Q)
                        {
                            gameOver = true;
                        }
                    }
                    continue;
                }
                
                // Çıkış kontrolü
                if (Console.KeyAvailable)
                {
                    ProcessInput(currentTime, ref lastPlayerShot);
                }
                
                // Oyuncu hareketi
                if ((currentTime - lastUpdate).TotalMilliseconds >= 75) // 50'den 75'e yavaşlatıldı
                {
                    Update();
                    lastUpdate = currentTime;
                }
                
                // Düşman hareketi
                if ((currentTime - lastEnemyMove).TotalMilliseconds >= GetEnemyMoveSpeed())
                {
                    MoveEnemies();
                    lastEnemyMove = currentTime;
                }
                
                // Düşman ateş
                if ((currentTime - lastEnemyShot).TotalMilliseconds >= GetEnemyShotInterval())
                {
                    EnemyShoot();
                    lastEnemyShot = currentTime;
                }
                
                Render();
                Thread.Sleep(16); // ~60 FPS
            }
            
            ShowGameOver();
        }
        
        private void Initialize()
        {
            player = new Player(WIDTH / 2, HEIGHT - 3);
            enemies = new List<Enemy>();
            bullets = new List<Bullet>();
            enemyBullets = new List<EnemyBullet>();
            powerUps = new List<PowerUp>();
            
            CreateEnemies();
        }
        
        private void CreateEnemies()
        {
            enemies.Clear();
            int rows = Math.Min(3 + level - 1, 5);
            int cols = 11;
            
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    int x = 10 + col * 5;
                    int y = 5 + row * 2; // UI 4 satır kapladığı için +2 offset
                    enemies.Add(new Enemy(x, y, GetEnemyType(row)));
                }
            }
        }
        
        private EnemyType GetEnemyType(int row)
        {
            // Alt satırlar daha güçlü
            if (row == 0) return EnemyType.Strong;
            if (row == 1) return EnemyType.Medium;
            return EnemyType.Weak;
        }
        
        private void ProcessInput(DateTime currentTime, ref DateTime lastPlayerShot)
        {
            var key = Console.ReadKey(true);
            
            switch (key.Key)
            {
                case ConsoleKey.LeftArrow:
                    player.MoveLeft(WIDTH);
                    break;
                case ConsoleKey.RightArrow:
                    player.MoveRight(WIDTH);
                    break;
                case ConsoleKey.Spacebar:
                    // Ateş hızını kontrol et
                    int fireRate = player.HasRapidFire ? 150 : 300; // RapidFire durumunda 2x hızlı
                    if ((currentTime - lastPlayerShot).TotalMilliseconds >= fireRate)
                    {
                        Shoot();
                        lastPlayerShot = currentTime;
                    }
                    break;
                case ConsoleKey.Escape:
                    paused = true;
                    break;
                case ConsoleKey.Q:
                    gameOver = true;
                    break;
            }
        }
        
        private void Shoot()
        {
            // Oyuncu gemisi 3 karakterli, mermiyi ortadan çıkar (X+1, Y-1)
            bullets.Add(new Bullet(player.X + 1, player.Y - 1));
            
            // Çift mermi power-up'ı varsa ikinci mermi
            if (player.HasDoubleBullet)
            {
                bullets.Add(new Bullet(player.X + 1, player.Y - 2));
            }
            
            SoundManager.PlayShootSound();
        }
        
        private void Update()
        {
            // Mermi hareketi
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                bullets[i].Move();
                if (bullets[i].Y < 0)
                {
                    bullets.RemoveAt(i);
                }
            }
            
            // Düşman mermisi hareketi
            for (int i = enemyBullets.Count - 1; i >= 0; i--)
            {
                enemyBullets[i].Move();
                if (enemyBullets[i].Y > HEIGHT)
                {
                    enemyBullets.RemoveAt(i);
                }
            }
            
            // Power-up hareketi
            for (int i = powerUps.Count - 1; i >= 0; i--)
            {
                powerUps[i].Move();
                if (powerUps[i].Y > HEIGHT)
                {
                    powerUps.RemoveAt(i);
                }
            }
            
            // Çarpışma kontrolü
            CheckCollisions();
            
            // Seviye tamamlandı kontrolü
            if (enemies.Count == 0)
            {
                SoundManager.PlayLevelUpSound();
                level++;
                score += 100 * level;
                CreateEnemies();
                bullets.Clear();
                enemyBullets.Clear();
            }
        }
        
        private void MoveEnemies()
        {
            if (enemies.Count == 0) return;
            
            bool hitWall = false;
            int currentDirection = enemies[0].Direction;
            
            // Kenar kontrolü - duvara çarptı mı? En uç düşmanları kontrol et
            foreach (var enemy in enemies)
            {
                if ((enemy.Direction > 0 && enemy.X + 2 >= WIDTH - 2) || 
                    (enemy.Direction < 0 && enemy.X <= 1))
                {
                    hitWall = true;
                    break;
                }
            }
            
            if (hitWall)
            {
                // Duvara çarptıysa: yön değiştir ve aşağı in
                int newDirection = -currentDirection;
                foreach (var enemy in enemies)
                {
                    enemy.Direction = newDirection;
                    enemy.Y++;
                }
            }
            else
            {
                // Normal hareket
                foreach (var enemy in enemies)
                {
                    enemy.Move();
                }
            }
            
            // Oyuncuya ulaştı mı kontrolü
            foreach (var enemy in enemies)
            {
                if (enemy.Y >= HEIGHT - 4)
                {
                    gameOver = true;
                    return;
                }
            }
        }
        
        private void EnemyShoot()
        {
            if (enemies.Count == 0) return;
            
            // Rastgele bir düşman ateş eder
            if (random.Next(100) < 35) // %35 şans
            {
                var shooter = enemies[random.Next(enemies.Count)];
                // T şekli düşman, mermiyi alt ortan çıkar (X+1, Y+1)
                enemyBullets.Add(new EnemyBullet(shooter.X + 1, shooter.Y + 1));
                SoundManager.PlayEnemyShootSound();
            }
        }
        
        private void CheckCollisions()
        {
            // Oyuncu mermisi - Düşman
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                for (int j = enemies.Count - 1; j >= 0; j--)
                {
                    // T şekli düşman için collision kontrolü (üst geniş, alt dar)
                    if ((bullets[i].Y == enemies[j].Y && (bullets[i].X == enemies[j].X || bullets[i].X == enemies[j].X + 1 || bullets[i].X == enemies[j].X + 2)) ||
                        (bullets[i].Y == enemies[j].Y + 1 && bullets[i].X == enemies[j].X + 1))
                    {
                        score += enemies[j].GetPoints();
                        
                        SoundManager.PlayExplosionSound();
                        
                        // Düşen power-up'ı rastgele oluştur (seviye ilerledikçe artan şans)
                        if (random.Next(100) < 5 + level * 2) // %5 seviye 1, %15 seviye 5, %25+ seviye 10+
                        {
                            var powerUpType = (PowerUpType)random.Next(3);
                            powerUps.Add(new PowerUp(enemies[j].X + 1, enemies[j].Y, powerUpType));
                        }
                        
                        enemies.RemoveAt(j);
                        bullets.RemoveAt(i);
                        break;
                    }
                }
            }
            
            // Düşman mermisi - Oyuncu
            for (int i = enemyBullets.Count - 1; i >= 0; i--)
            {
                // 3 karakterli oyuncu gemisi için collision kontrolü
                if ((enemyBullets[i].Y == player.Y || enemyBullets[i].Y == player.Y - 1) && 
                    (enemyBullets[i].X == player.X || enemyBullets[i].X == player.X + 1 || enemyBullets[i].X == player.X + 2))
                {
                    enemyBullets.RemoveAt(i);
                    
                    // Kalkan varsa hasarı önle
                    if (!player.HasShield)
                    {
                        SoundManager.PlayHitSound();
                        lives--;
                        
                        // Canlar bitti
                        if (lives <= 0)
                        {
                            gameOver = true;
                            return;
                        }
                        
                        // Yeniden başlat
                        bullets.Clear();
                        enemyBullets.Clear();
                    }
                    break;
                }
            }
            
            // Power-up - Oyuncu
            for (int i = powerUps.Count - 1; i >= 0; i--)
            {
                // 3 karakterli oyuncu gemisi için collision kontrolü
                if ((powerUps[i].Y == player.Y || powerUps[i].Y == player.Y - 1) && 
                    (powerUps[i].X == player.X || powerUps[i].X == player.X + 1 || powerUps[i].X == player.X + 2))
                {
                    // Power-up'ı aktifleştir (seviye başına süre azalır)
                    SoundManager.PlayPowerUpSound();
                    DateTime now = DateTime.Now;
                    switch (powerUps[i].Type)
                    {
                        case PowerUpType.RapidFire:
                            int rapidFireSeconds = Math.Max(2, 5 - level / 2); // Seviye başına -0.5 saniye
                            player.RapidFireEnd = now.AddSeconds(rapidFireSeconds);
                            break;
                        case PowerUpType.Shield:
                            int shieldSeconds = Math.Max(3, 7 - level / 2); // Seviye başına -0.5 saniye
                            player.ShieldEnd = now.AddSeconds(shieldSeconds);
                            break;
                        case PowerUpType.DoubleBullet:
                            int doubleBulletSeconds = Math.Max(3, 8 - level / 2); // Seviye başına -0.5 saniye
                            player.DoubleBulletEnd = now.AddSeconds(doubleBulletSeconds);
                            break;
                    }
                    
                    powerUps.RemoveAt(i);
                    break;
                }
            }
        }
        
        private void Render()
        {
            Console.SetCursorPosition(0, 0);
            
            // Ekran temizleme
            Console.Clear();
            
            // Çerçeve çizimi
            DrawBorder();
            
            // UI bilgileri
            DrawUI();
            
            // Oyuncu gemisi
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.SetCursorPosition(player.X - 1, player.Y);
            Console.Write("╔═╗");
            Console.SetCursorPosition(player.X, player.Y - 1);
            Console.Write("║");
            
            // Düşmanlar - T şeklinde uzay gemileri
            foreach (var enemy in enemies)
            {
                Console.ForegroundColor = enemy.Color;
                // T şekli uzay gemisi: üst geniş, alt dar
                Console.SetCursorPosition(enemy.X, enemy.Y);
                Console.Write("╔═╗"); // Üst satır
                Console.SetCursorPosition(enemy.X + 1, enemy.Y + 1);
                Console.Write("║"); // Alt satır (orta)
            }
            
            // Mermiler
            Console.ForegroundColor = ConsoleColor.Yellow;
            foreach (var bullet in bullets)
            {
                Console.SetCursorPosition(bullet.X, bullet.Y);
                Console.Write("│");
            }
            
            // Düşman mermileri
            Console.ForegroundColor = ConsoleColor.Red;
            foreach (var bullet in enemyBullets)
            {
                Console.SetCursorPosition(bullet.X, bullet.Y);
                Console.Write("│");
            }
            
            // Power-up'lar
            foreach (var powerUp in powerUps)
            {
                Console.ForegroundColor = powerUp.Color;
                Console.SetCursorPosition(powerUp.X, powerUp.Y);
                Console.Write(powerUp.Symbol);
            }
        }
        
        private void DrawBorder()
        {
            Console.ForegroundColor = ConsoleColor.White;
            
            // Oyun başlığı
            Console.SetCursorPosition(0, 0);
            Console.Write("╔");
            for (int x = 1; x < WIDTH - 1; x++)
            {
                Console.Write("═");
            }
            Console.Write("╗");
            
            // UI bölümü için boş alan
            Console.SetCursorPosition(0, 4);
            Console.Write("╠");
            for (int x = 1; x < WIDTH - 1; x++)
            {
                Console.Write("═");
            }
            Console.Write("╣");
            
            // Alt çizgi
            Console.SetCursorPosition(0, HEIGHT);
            Console.Write("╚");
            for (int x = 1; x < WIDTH - 1; x++)
            {
                Console.Write("═");
            }
            Console.Write("╝");
            
            // Yan çizgiler
            for (int y = 0; y <= HEIGHT; y++)
            {
                Console.SetCursorPosition(0, y);
                Console.Write("║");
                Console.SetCursorPosition(WIDTH - 1, y);
                Console.Write("║");
            }
            
            // Başlık yazısı
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.SetCursorPosition(WIDTH / 2 - 6, 0);
            Console.Write(" SPACE INVADERS ");
        }
        
        private void DrawUI()
        {
            // Skor - Sarı
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.SetCursorPosition(2, 1);
            Console.Write("SCORE:");
            Console.SetCursorPosition(2, 2);
            Console.Write(score.ToString().PadLeft(6));
            
            // Seviye - Yeşil
            Console.ForegroundColor = ConsoleColor.Green;
            Console.SetCursorPosition(15, 1);
            Console.Write("LEVEL:");
            Console.SetCursorPosition(15, 2);
            Console.Write(level.ToString().PadLeft(3));
            
            // Canlar - Kırmızı kalp
            Console.ForegroundColor = ConsoleColor.Red;
            Console.SetCursorPosition(28, 1);
            Console.Write("LIVES:");
            Console.SetCursorPosition(28, 2);
            Console.Write(new string('♥', lives) + new string(' ', 3 - lives));
            
            // Power-Up'lar
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.SetCursorPosition(40, 1);
            Console.Write("POWER:");
            
            int powerUpPos = 40;
            Console.SetCursorPosition(powerUpPos, 2);
            
            bool hasAnyPower = false;
            if (player.HasRapidFire)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                int timeLeft = (int)(player.RapidFireEnd - DateTime.Now).TotalSeconds;
                Console.Write($"**{timeLeft} ");
                hasAnyPower = true;
            }
            if (player.HasShield)
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                int timeLeft = (int)(player.ShieldEnd - DateTime.Now).TotalSeconds;
                Console.Write($"[]{timeLeft} ");
                hasAnyPower = true;
            }
            if (player.HasDoubleBullet)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                int timeLeft = (int)(player.DoubleBulletEnd - DateTime.Now).TotalSeconds;
                Console.Write($"::{timeLeft} ");
                hasAnyPower = true;
            }
            
            if (!hasAnyPower)
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write("NONE");
            }
            
            // Kontrol tuşları
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.SetCursorPosition(60, 1);
            Console.Write("←→:Move SPACE:Fire ESC:Pause");
        }
        
        private void ShowPauseMenu()
        {
            Render();
            
            Console.ForegroundColor = ConsoleColor.Yellow;
            int centerX = WIDTH / 2 - 10;
            int centerY = HEIGHT / 2;
            
            Console.SetCursorPosition(centerX, centerY - 1);
            Console.Write("╔════════════════╗");
            Console.SetCursorPosition(centerX, centerY);
            Console.Write("║   PAUSED       ║");
            Console.SetCursorPosition(centerX, centerY + 1);
            Console.Write("║                ║");
            Console.SetCursorPosition(centerX, centerY + 2);
            Console.Write("║ ESC: Resume    ║");
            Console.SetCursorPosition(centerX, centerY + 3);
            Console.Write("║ Q: Quit        ║");
            Console.SetCursorPosition(centerX, centerY + 4);
            Console.Write("╚════════════════╝");
            
            Thread.Sleep(100);
        }
        
        private void ShowGameOver()
        {
            Console.Clear();
            
            int centerY = HEIGHT / 2;
            
            // Başlık
            Console.ForegroundColor = ConsoleColor.Red;
            Console.SetCursorPosition(WIDTH / 2 - 5, centerY - 2);
            Console.Write("GAME OVER!");
            
            // Ayırıcı çizgi
            Console.SetCursorPosition(WIDTH / 2 - 10, centerY - 1);
            Console.Write("════════════════════");
            
            // Skor
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.SetCursorPosition(WIDTH / 2 - 10, centerY + 1);
            Console.Write("Final Score:");
            Console.SetCursorPosition(WIDTH / 2 + 3, centerY + 1);
            Console.Write(score.ToString().PadLeft(8));
            
            // Seviye
            Console.ForegroundColor = ConsoleColor.Green;
            Console.SetCursorPosition(WIDTH / 2 - 10, centerY + 2);
            Console.Write("Level Reached:");
            Console.SetCursorPosition(WIDTH / 2 + 4, centerY + 2);
            Console.Write(level.ToString().PadLeft(5));
            
            // Alt ayırıcı
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.SetCursorPosition(WIDTH / 2 - 10, centerY + 3);
            Console.Write("════════════════════");
            
            // Mesaj
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.SetCursorPosition(WIDTH / 2 - 10, centerY + 5);
            Console.Write("Thanks for playing!");
            
            Console.ResetColor();
            Console.SetCursorPosition(0, HEIGHT + 2);
            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }
        
        private int GetEnemyMoveSpeed()
        {
            // Seviye 1: 800ms, Seviye 10: 400ms, Seviye 20+: 200ms (minimum)
            return Math.Max(200, 800 - level * 30);
        }
        
        private int GetEnemyShotInterval()
        {
            // Seviye 1: 1000ms, Seviye 10: 700ms, Seviye 20+: 400ms (minimum)
            return Math.Max(400, 1000 - level * 50);
        }
    }

    // Oyuncu Sınıfı
    class Player
    {
        public int X { get; set; }
        public int Y { get; set; }
        
        public DateTime RapidFireEnd { get; set; } = DateTime.MinValue;
        public DateTime ShieldEnd { get; set; } = DateTime.MinValue;
        public DateTime DoubleBulletEnd { get; set; } = DateTime.MinValue;
        
        public bool HasRapidFire => DateTime.Now < RapidFireEnd;
        public bool HasShield => DateTime.Now < ShieldEnd;
        public bool HasDoubleBullet => DateTime.Now < DoubleBulletEnd;
        
        public Player(int x, int y)
        {
            X = x;
            Y = y;
        }
        
        public void MoveLeft(int width)
        {
            if (X > 1)
                X--;
        }
        
        public void MoveRight(int width)
        {
            if (X < width - 2)
                X++;
        }
    }

    // Düşman Sınıfı
    enum EnemyType
    {
        Weak,
        Medium,
        Strong
    }

    class Enemy
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Direction { get; set; }
        public EnemyType Type { get; }
        public ConsoleColor Color => GetColor();
        
        public Enemy(int x, int y, EnemyType type)
        {
            X = x;
            Y = y;
            Direction = 1;
            Type = type;
        }
        
        public void Move()
        {
            X += Direction;
        }
        
        private ConsoleColor GetColor()
        {
            return Type switch
            {
                EnemyType.Weak => ConsoleColor.Green,
                EnemyType.Medium => ConsoleColor.Yellow,
                EnemyType.Strong => ConsoleColor.Magenta,
                _ => ConsoleColor.White
            };
        }
        
        public int GetPoints()
        {
            return Type switch
            {
                EnemyType.Weak => 10,
                EnemyType.Medium => 20,
                EnemyType.Strong => 30,
                _ => 0
            };
        }
    }

    // Mermi Sınıfı
    class Bullet
    {
        public int X { get; set; }
        public int Y { get; set; }
        
        public Bullet(int x, int y)
        {
            X = x;
            Y = y;
        }
        
        public void Move()
        {
            Y--;
        }
    }

    // Düşman Mermisi Sınıfı
    class EnemyBullet
    {
        public int X { get; set; }
        public int Y { get; set; }
        
        public EnemyBullet(int x, int y)
        {
            X = x;
            Y = y;
        }
        
        public void Move()
        {
            Y++;
        }
    }

    // Power-Up Sınıfları
    enum PowerUpType
    {
        RapidFire,    // Hızlı ateş
        Shield,       // Kalkan
        DoubleBullet  // Çift mermi
    }

    class PowerUp
    {
        public int X { get; set; }
        public int Y { get; set; }
        public PowerUpType Type { get; }
        public ConsoleColor Color => GetColor();
        public string Symbol => GetSymbol();
        
        public PowerUp(int x, int y, PowerUpType type)
        {
            X = x;
            Y = y;
            Type = type;
        }
        
        public void Move()
        {
            Y++;
        }
        
        private ConsoleColor GetColor()
        {
            return Type switch
            {
                PowerUpType.RapidFire => ConsoleColor.Yellow,
                PowerUpType.Shield => ConsoleColor.Cyan,
                PowerUpType.DoubleBullet => ConsoleColor.Green,
                _ => ConsoleColor.White
            };
        }
        
        private string GetSymbol()
        {
            return Type switch
            {
                PowerUpType.RapidFire => "**",
                PowerUpType.Shield => "[]",
                PowerUpType.DoubleBullet => "::",
                _ => "??"
            };
        }
    }

    // Ses Efektleri Sınıfı
    static class SoundManager
    {
        private static bool soundsEnabled = true;
        
        public static void PlaySound(string soundName)
        {
            if (!soundsEnabled) return;
            
            try
            {
                // macOS için afplay kullanıyoruz
                var soundPath = $"/System/Library/Sounds/{soundName}.aiff";
                Process.Start(new ProcessStartInfo
                {
                    FileName = "afplay",
                    Arguments = soundPath,
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
            }
            catch
            {
                // Ses çalınamazsa sessizce geç
            }
        }
        
        public static void PlayShootSound() => PlaySound("Hero");
        public static void PlayEnemyShootSound() => PlaySound("Sosumi");
        public static void PlayExplosionSound() => PlaySound("Glass");
        public static void PlayPowerUpSound() => PlaySound("Bottle");
        public static void PlayHitSound() => PlaySound("Frog");
        public static void PlayLevelUpSound() => PlaySound("Ping");
        
        public static void EnableSounds(bool enable) => soundsEnabled = enable;
    }
}
