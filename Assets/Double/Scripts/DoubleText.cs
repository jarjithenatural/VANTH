using System.Collections.Generic;
using Vanth.Flow;

namespace Vanth.TheDouble
{
    /// <summary>The few words of the hand test, English and Georgian.</summary>
    public static class DoubleText
    {
        static readonly Dictionary<string, (string en, string ka)> words = new Dictionary<string, (string, string)>
        {
            ["dbl.lever"] = ("hold the lever", "დააჭირე და გეჭიროს ბერკეტი"),
            ["dbl.crank"] = ("hold to turn the crank", "დააჭირე და ატრიალე სახელური"),
            ["dbl.set"] = ("set it down", "დადგი"),
            ["dbl.setknows"] = ("set it down: it goes on with what it knows", "დადგი: გააგრძელებს იმას, რაც იცის"),
            ["dbl.showhold"] = ("hold", "გეჭიროს"),
            ["dbl.show"] = ("and use something: it learns", "და გამოიყენე რამე: ისწავლის"),
            ["dbl.tap"] = ("tap", "დააჭირე"),
            ["dbl.call"] = ("call it", "დაუძახე"),
            ["dbl.showing"] = ("it is watching", "გიყურებს"),
            ["dbl.coming"] = ("it is coming", "მოდის"),
            ["dbl.fast"] = ("overdrive", "ფორსაჟი"),
            ["dbl.warn"] = ("let go, it is getting too hot", "გაუშვი, ძალიან ცხელდება"),
            ["dbl.hot"] = ("too hot: it has to cool", "ძალიან ცხელია: უნდა გაგრილდეს"),
            ["dbl.hotcall"] = ("too hot: it comes when it has cooled", "ძალიან ცხელია: გაგრილდება და მოვა"),
            ["dbl.waits"] = ("it waits until it has cooled", "გაგრილებას ელოდება"),
            ["dbl.knowsnothing"] = ("it knows nothing yet: show it something first", "ჯერ არაფერი იცის: ჯერ რამე აჩვენე"),
            ["dbl.noroom"] = ("no flat floor for it here", "აქ სწორი ადგილი არ არის"),
            ["dbl.far"] = ("it cannot reach that from here", "აქედან ვერ მისწვდება"),
            ["dbl.nothing"] = ("nothing was shown", "არაფერი გიჩვენებია"),
        };
        /// <summary>A chapter brings its own words.</summary>
        public static void Add(string key, string en, string ka) => words[key] = (en, ka);
        public static string T(string key) => words.TryGetValue(key, out var w) ? (Loc.IsGeorgian ? w.ka : w.en) : Loc.T(key);
    }
}
