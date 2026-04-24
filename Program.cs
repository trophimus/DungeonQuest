// ============================================================
// DungeonQuest - Text-Based RPG with Machine Learning
// Final Project - C# WinForms
// 
// PROGRAM OVERVIEW:
//   This is the application entry point. It initializes the
//   database, then launches the main login/home screen.
// ============================================================

using System;
using System.Windows.Forms;
using DungeonQuest.Database;

namespace DungeonQuest
{
    static class Program
    {
        // [Main] - The very first method that runs when the app starts.
        // STAThread means "Single-Threaded Apartment" -- required for WinForms.
        [STAThread]
        static void Main()
        {
            // Enable modern visual styles (rounded buttons, etc.)
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Initialize our SQLite database before any form opens.
            // This creates the tables if they don't already exist.
            DatabaseManager.InitializeDatabase();

            // Launch the starting form (the main menu / home screen)
            Application.Run(new Forms.FormMainMenu());
        }
    }
}
