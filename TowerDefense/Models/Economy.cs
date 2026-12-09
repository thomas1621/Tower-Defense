using System;
using TowerDefense.Models.Objet;
namespace TowerDefense.Models;

public class Economy : IWallet
{
    public int Gold { get; private set; }

    public Economy(int startingGold)
    {
        if (startingGold < 0)
        {
            throw new ArgumentException("Starting gold cannot be negative.");
        }
        Gold = startingGold;
    }

    public bool TrySpend(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentException("Amount to spend cannot be negative.");
        }

        if (Gold >= amount)
        {
            Gold -= amount;
            return true;
        }
        return false;
    }

    public void Add(int amount)
    {
        if (amount < 0)
        {
            throw new ArgumentException("Amount to add cannot be negative.");
        }
        Gold += amount;
    }
}