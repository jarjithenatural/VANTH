using System.Collections.Generic;
using UnityEngine;
using Vanth.Flow;
using Vanth.TheDouble;

namespace Vanth.Facility
{
    /// <summary>The few words on the screen of the Plant, English and Georgian. They only name what a hand does, and why something did not work.</summary>
    public static class PlantText
    {
        static readonly Dictionary<string, (string en, string ka)> words = new Dictionary<string, (string, string)>
        {
            ["pla.chain"] = ("hold to pull the chain", "დააჭირე და სწიე ჯაჭვი"), ["pla.wheel"] = ("hold to turn the wheel", "დააჭირე და ატრიალე ბორბალი"), ["pla.shut"] = ("hold to shut the damper", "დააჭირე და დაკეტე სარქველი"), ["pla.open"] = ("hold to open the damper", "დააჭირე და გააღე სარქველი"), ["pla.lock"] = ("hold to loosen the clamp", "დააჭირე და მოუშვი დამჭერი"), ["pla.pump"] = ("hold to charge the spring", "დააჭირე და დაჭიმე ზამბარა"),
            ["pla.on"] = ("switch on", "ჩართე"), ["pla.off"] = ("switch off", "გამორთე"), ["pla.close"] = ("close", "ჩართე"), ["pla.trip"] = ("trip", "გამორთე"), ["pla.clutch"] = ("clutch in", "ჩართე ქურო"), ["pla.push"] = ("push", "გააღე"), ["pla.door"] = ("open", "გააღე"), ["pla.call"] = ("call the lift", "გამოიძახე ლიფტი"), ["pla.ride"] = ("go down", "ჩადი ქვემოთ"), ["pla.take"] = ("take the arm", "აიღე ხელი"), ["pla.read"] = ("read", "წაიკითხე"),
            ["pla.pressure"] = ("the pressure holds the wheel", "წნევა აკავებს ბორბალს"), ["pla.spring"] = ("the spring is slack", "ზამბარა მოშვებულია"), ["pla.novolt"] = ("no control voltage: it will not hold", "მართვის ძაბვა არ არის: ვერ ჩერდება"), ["pla.earth"] = ("earth fault: it tripped", "მიწასთან შეერთება: გამოირთო"), ["pla.lamps"] = ("not all four lamps are green", "ოთხივე ნათურა მწვანე არ არის"), ["pla.weak"] = ("the starter is too slow", "დამწყები ძალიან ნელია"), ["pla.load"] = ("too much air too early: it tripped", "ჰაერი ნაადრევად გაუშვი: გამოირთო"), ["pla.locked"] = ("the shaft is locked", "ლილვი ჩაკეტილია"),
            ["pla.bolted"] = ("bolted from the other side", "მეორე მხრიდან არის ჩაკეტილი"), ["pla.noair"] = ("no ventilation: the lift stands", "ვენტილაცია არ არის: ლიფტი დგას"), ["pla.behind"] = ("shut", "ჩაკეტილია"), ["pla.nogrip"] = ("the arm has no grip for that", "ხელი ამას ვერ მოკიდებს"), ["pla.stairs"] = ("the arm waits at the foot of the stairs", "ხელი კიბესთან გელოდება"), ["pla.back"] = ("put it back", "დააბრუნე"),
        };
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Teach() { foreach (var w in words) DoubleText.Add(w.Key, w.Value.en, w.Value.ka); }
    }
}
