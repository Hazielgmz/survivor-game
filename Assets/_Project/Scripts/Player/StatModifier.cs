using System;

public enum StatModifierType { Flat, Percent }

[Serializable]
public class StatModifier
{
    public StatType stat;
    public StatModifierType type;
    public float value;

    public StatModifier(StatType stat, StatModifierType type, float value)
    {
        this.stat = stat;
        this.type = type;
        this.value = value;
    }
}
