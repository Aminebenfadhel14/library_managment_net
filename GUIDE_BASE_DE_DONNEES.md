# 📚 Guide Complet - Base de Données et Utilisation

## 🗄️ 1. CONNEXION À LA BASE DE DONNÉES

### ✅ Oui, ce projet est connecté à une base de données !

Le projet utilise **Microsoft SQL Server LocalDB**, une version locale de SQL Server qui s'installe automatiquement avec Visual Studio.

**Fichier de configuration :** `appsettings.json`
```json
"ConnectionStrings": {
  "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=LibraryDB;..."
}
```

- **Type de base :** SQL Server LocalDB
- **Nom de la base :** LibraryDB
- **Emplacement :** Base de données locale sur votre ordinateur

---

## 👀 2. COMMENT VOIR LES TABLES DE LA BASE DE DONNÉES

### Méthode 1 : Visual Studio (Recommandé pour débutants)

1. **Ouvrir Visual Studio**
2. **Menu :** `View` → `SQL Server Object Explorer`
3. **Développer :** `(localdb)\MSSQLLocalDB` → `Databases` → `LibraryDB`
4. **Cliquer sur :** `Tables`
5. **Vous verrez toutes les tables :**
   - `AspNetUsers` (comptes utilisateurs)
   - `AspNetRoles` (rôles : Admin, User)
   - `Authors` (auteurs)
   - `Books` (livres)
   - `Loans` (emprunts)
   - `Reservations` (réservations)

6. **Pour voir les données :** Clic droit sur une table → `View Data`

### Méthode 2 : SQL Server Management Studio (SSMS)

1. **Télécharger SSMS :** https://aka.ms/ssmsfullsetup
2. **Installer et ouvrir SSMS**
3. **Se connecter avec :**
   - Server name: `(localdb)\MSSQLLocalDB`
   - Authentication: Windows Authentication
4. **Développer :** Databases → LibraryDB → Tables
5. **Clic droit sur une table →** `Select Top 1000 Rows`

### Méthode 3 : Azure Data Studio (Gratuit et Moderne)

1. **Télécharger :** https://aka.ms/azuredatastudio
2. **Installer et ouvrir**
3. **Nouvelle connexion :**
   - Server: `(localdb)\MSSQLLocalDB`
   - Database: `LibraryDB`
4. **Explorer les tables dans le panneau de gauche**

---

## 👨‍💼 3. COMMENT CRÉER UN COMPTE ADMIN

### Méthode 1 : Via l'Interface Web (Recommandé)

1. **Démarrer l'application :** `dotnet run`
2. **Ouvrir :** http://localhost:5253
3. **Créer un compte :**
   - Cliquer sur "Register" (S'inscrire)
   - Remplir le formulaire (Email, Password)
   - Cliquer sur "Register"
4. **Se connecter avec ce compte**
5. **Ouvrir Visual Studio SQL Server Object Explorer**
6. **Aller dans :** LibraryDB → Tables → `AspNetUsers`
7. **Trouver votre utilisateur** (par email)
8. **Noter l'ID** (colonne `Id`)
9. **Aller dans :** `AspNetRoles` → Noter l'ID du rôle "Admin"
10. **Aller dans :** `AspNetUserRoles`
11. **Ajouter une ligne :**
    - `UserId` : L'ID de votre utilisateur
    - `RoleId` : L'ID du rôle Admin

### Méthode 2 : Via SQL (Plus Rapide)

1. **Ouvrir SQL Server Object Explorer dans Visual Studio**
2. **Clic droit sur LibraryDB →** `New Query`
3. **Exécuter ce script :**

```sql
-- Trouver votre utilisateur (remplacez l'email)
DECLARE @UserId NVARCHAR(450);
SELECT @UserId = Id FROM AspNetUsers WHERE Email = 'votre-email@example.com';

-- Trouver le rôle Admin
DECLARE @AdminRoleId NVARCHAR(450);
SELECT @AdminRoleId = Id FROM AspNetRoles WHERE Name = 'Admin';

-- Ajouter le rôle Admin à l'utilisateur
IF NOT EXISTS (SELECT 1 FROM AspNetUserRoles WHERE UserId = @UserId AND RoleId = @AdminRoleId)
BEGIN
    INSERT INTO AspNetUserRoles (UserId, RoleId)
    VALUES (@UserId, @AdminRoleId);
    PRINT 'Compte Admin créé avec succès!';
END
ELSE
BEGIN
    PRINT 'L''utilisateur est déjà Admin!';
END
```

4. **Remplacer** `'votre-email@example.com'` par votre email
5. **Exécuter** (F5)

### Méthode 3 : Compte Admin Automatique

Le projet crée automatiquement un compte admin au démarrage :
- **Email :** `admin@local.dev`
- **Password :** `Admin123!`

**⚠️ Important :** Ce compte est recréé seulement si la base est vide.

---

## 📖 4. COMMENT AJOUTER DES LIVRES

### Méthode 1 : Via l'Interface Web (Recommandé)

1. **Se connecter avec un compte Admin**
2. **Aller sur :** http://localhost:5253/Books
3. **Cliquer sur :** `+ Add New Book` (en haut à gauche)
4. **Remplir le formulaire :**
   - **Title :** Titre du livre
   - **Author :** Sélectionner un auteur (ou créer-en un d'abord)
   - **Genre :** Action, Romantic, Fantasy, etc.
   - **Language :** English, French, Spanish, etc.
5. **Cliquer sur :** `Create`
6. **Le livre apparaît dans la liste !**

### Méthode 2 : Créer un Auteur d'abord

Si vous voulez ajouter un livre d'un nouvel auteur :

1. **Aller sur :** http://localhost:5253/Authors
2. **Cliquer sur :** `Create New`
3. **Remplir :**
   - **Full Name :** Nom complet de l'auteur
   - **Country :** Pays d'origine
4. **Cliquer sur :** `Create`
5. **Maintenant vous pouvez créer un livre avec cet auteur**

### Méthode 3 : Via SQL (Pour les Avancés)

1. **Ouvrir SQL Server Object Explorer**
2. **Clic droit sur LibraryDB →** `New Query`
3. **Exécuter :**

```sql
-- D'abord, créer un auteur (si nécessaire)
INSERT INTO Authors (FullName, Country)
VALUES ('Nom Auteur', 'Pays');

-- Ensuite, créer le livre
DECLARE @AuthorId INT;
SELECT @AuthorId = Id FROM Authors WHERE FullName = 'Nom Auteur';

INSERT INTO Books (Title, AuthorId, Genre, Language, IsAvailable)
VALUES ('Titre du Livre', @AuthorId, 'Genre', 'Language', 1);
```

---

## 🔧 5. CORRECTION DU BUG DE SUPPRESSION DES COMPTES

**Problème résolu !** 

Le code a été modifié pour **ne plus supprimer** la base de données à chaque démarrage.

**Avant :** La base était supprimée et recréée → perte de toutes les données
**Maintenant :** La base est mise à jour avec les migrations → les données sont conservées

**Fichier modifié :** `Program.cs`

---

## 📊 6. STRUCTURE DES TABLES

### Table : `AspNetUsers`
- `Id` : Identifiant unique
- `UserName` : Nom d'utilisateur
- `Email` : Email
- `PasswordHash` : Mot de passe crypté

### Table : `AspNetRoles`
- `Id` : Identifiant du rôle
- `Name` : Nom du rôle (Admin, User)

### Table : `AspNetUserRoles`
- `UserId` : ID de l'utilisateur
- `RoleId` : ID du rôle

### Table : `Authors`
- `Id` : Identifiant
- `FullName` : Nom complet
- `Country` : Pays

### Table : `Books`
- `Id` : Identifiant
- `Title` : Titre
- `AuthorId` : ID de l'auteur
- `Genre` : Genre
- `Language` : Langue
- `IsAvailable` : Disponible (true/false)

### Table : `Loans`
- `Id` : Identifiant
- `BookId` : ID du livre
- `UserId` : ID de l'utilisateur
- `LoanDate` : Date d'emprunt
- `DueDate` : Date d'échéance
- `ReturnDate` : Date de retour (null si pas retourné)

### Table : `Reservations`
- `Id` : Identifiant
- `BookId` : ID du livre
- `UserId` : ID de l'utilisateur
- `ReservationDate` : Date de réservation
- `Status` : Statut (Pending, Ready, Completed, etc.)
- `QueuePosition` : Position dans la file

---

## 🚀 7. DÉMARRAGE RAPIDE

1. **Lancer l'application :**
   ```bash
   dotnet run
   ```

2. **Ouvrir :** http://localhost:5253

3. **Créer un compte :** Cliquer sur "Register"

4. **Devenir Admin :** Suivre la section 3 ci-dessus

5. **Ajouter des livres :** Aller sur /Books → Add New Book

6. **Voir la base de données :** Visual Studio → SQL Server Object Explorer

---

## ❓ 8. QUESTIONS FRÉQUENTES

**Q : Où sont stockées les données ?**
R : Dans une base SQL Server LocalDB sur votre ordinateur.

**Q : Les données sont-elles perdues si je ferme l'application ?**
R : Non ! Les données restent dans la base de données.

**Q : Comment sauvegarder la base de données ?**
R : La base est automatiquement sauvegardée. Vous pouvez copier le fichier `.mdf` si nécessaire.

**Q : Comment réinitialiser la base de données ?**
R : Supprimer la base dans SQL Server Object Explorer, elle sera recréée au prochain démarrage.

**Q : Puis-je utiliser une vraie base SQL Server ?**
R : Oui ! Modifiez la connection string dans `appsettings.json`.

---

## 📝 NOTES IMPORTANTES

- ✅ Les comptes ne sont **plus supprimés** automatiquement
- ✅ La base de données est **persistante** entre les redémarrages
- ✅ Vous devez être **Admin** pour ajouter/modifier des livres
- ✅ Les utilisateurs normaux peuvent **réserver** et **emprunter** des livres

---

**Besoin d'aide ?** Vérifiez les logs dans la console ou les erreurs dans Visual Studio.

