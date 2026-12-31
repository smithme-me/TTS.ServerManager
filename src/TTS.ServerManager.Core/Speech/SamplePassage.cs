namespace TTS.ServerManager.Core.Speech;

/// <summary>A text to compare voices with. The first 4 are the usual ones of speech research, with most sounds of English.</summary>
public sealed record SamplePassage(string Name, string Text)
{
    public static IReadOnlyList<SamplePassage> All { get; } =
    [
        new(
            "The Rainbow Passage",
            "When the sunlight strikes raindrops in the air, they act as a prism and form a rainbow. The rainbow is a division of white "
            + "light into many beautiful colors. These take the shape of a long round arch, with its path high above, and its two ends "
            + "apparently beyond the horizon. There is, according to legend, a boiling pot of gold at one end. People look, but no one ever "
            + "finds it. When a man looks for something beyond his reach, his friends say he is looking for the pot of gold at the end of "
            + "the rainbow."),
        new(
            "The North Wind and the Sun",
            "The North Wind and the Sun were disputing which was the stronger, when a traveler came along wrapped in a warm cloak. They "
            + "agreed that the one who first succeeded in making the traveler take his cloak off should be considered stronger than the "
            + "other. Then the North Wind blew as hard as he could, but the more he blew the more closely did the traveler fold his cloak "
            + "around him; and at last the North Wind gave up the attempt. Then the Sun shined out warmly, and immediately the traveler took "
            + "off his cloak. And so the North Wind was obliged to confess that the Sun was the stronger of the two."),
        new(
            "The Grandfather Passage",
            "You wished to know all about my grandfather. Well, he is nearly ninety-three years old. He dresses himself in an ancient "
            + "black frock coat, usually minus several buttons; yet he still thinks as swiftly as ever. A long, flowing beard clings to his "
            + "chin, giving those who observe him a pronounced feeling of the utmost respect. When he speaks his voice is just a bit cracked "
            + "and quivers a trifle. Twice each day he plays skillfully and with zest upon our small organ. Except in the winter when the "
            + "ooze or snow or ice prevents, he slowly takes a short walk in the open air each day. We have often urged him to walk more and "
            + "smoke less, but he always answers, \"Banana Oil!\" Grandfather likes to be modern in his language."),
        new(
            "Harvard sentences, list 1",
            "The birch canoe slid on the smooth planks. Glue the sheet to the dark blue background. It's easy to tell the depth of a well. "
            + "These days a chicken leg is a rare dish. Rice is often served in round bowls. The juice of lemons makes fine punch. The box "
            + "was thrown beside the parked truck. The hogs were fed chopped corn and garbage. Four hours of steady work faced us. A large "
            + "size in stockings is hard to sell."),
        new(
            "Alice in Wonderland, the first lines",
            "Alice was beginning to get very tired of sitting by her sister on the bank, and of having nothing to do: once or twice she "
            + "had peeped into the book her sister was reading, but it had no pictures or conversations in it, \"and what is the use of a "
            + "book,\" thought Alice \"without pictures or conversations?\""),
        new(
            "Dialogue with emotions",
            "\"You came back!\" she cried, and she laughed until the tears came. \"I said that I would,\" he answered quietly. Then he saw the "
            + "empty chair. \"Where is he? What happened?\" She looked away. \"He left this morning,\" she whispered. \"He didn't even say "
            + "goodbye.\""),
        new(
            "Numbers, dates and names",
            "On Tuesday, March 14th, 2028, at 9:45 a.m., Dr. Siobhan O'Reilly paid $1,299.50 for 3 tickets to Reykjavik. Her flight, "
            + "number BA 2490, left from gate 17B. The trip of 1,885 km took about 3 1/4 hours, and it was -6 °C when she arrived."),
    ];
}
