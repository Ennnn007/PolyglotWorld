using PolyglotWorld.Models;
using static PolyglotWorld.Data.Qb;
using static PolyglotWorld.Models.CourseLevel;

namespace PolyglotWorld.Data;

public static partial class ContentData
{
    private static IEnumerable<CourseDef> English()
    {
        yield return Crs("en", Beginner, "English for Beginners", "Greetings, introductions, numbers and colours.",
            Les("Greetings & Introductions",
                "Useful phrases: Hello. / Good morning. / Good evening. / Goodbye.\nIntroduce yourself: My name is ... / I am from ... / Nice to meet you.",
                MC("Which sentence introduces yourself?", "My name is Anna.", "How old are you?", "See you tomorrow.", "I am hungry."),
                MC("What do you say when you meet someone for the first time?", "Nice to meet you.", "See you later.", "Excuse me.", "Good night."),
                Li("Good evening, how are you?", "Listen. What did the speaker say?", "Good evening, how are you?", "Good morning, how are you?", "Good evening, who are you?", "Good afternoon, how old are you?"),
                Li("My name is Daniel and I am from Malaysia.", "Listen. Where is Daniel from?", "Malaysia", "Singapore", "Japan", "England"),
                Wr("Complete the sentence: Nice to ____ you.", "meet"),
                Sp("Say in English: 'Nice to meet you.'", "Nice to meet you")),
            Les("Numbers & Colours",
                "Numbers: one, two, three ... ten, twenty, thirty.\nColours: red, blue, yellow, green, black, white.\nMix blue and yellow to make green.",
                MC("What colour do you get when you mix blue and yellow?", "Green", "Red", "Purple", "Orange"),
                MC("Which number comes after nineteen?", "Twenty", "Twelve", "Nine", "Thirty"),
                Li("I have three red apples.", "Listen. How many apples does the speaker have?", "3", "2", "5", "13"),
                Li("The sky is blue today.", "Listen. What colour is the sky?", "Blue", "Green", "Grey", "Red"),
                Wr("Write the number 7 in words.", "seven"),
                Sp("Say in English: 'I have five books.'", "I have five books")));

        yield return Crs("en", Intermediate, "English Intermediate", "Daily routines, the past tense and travel.",
            Les("Daily Routine",
                "Present simple: I wake up / She wakes up. Add -s or -es after he / she / it.\nFrequency words: always, usually, often, sometimes, never.",
                MC("She ____ to work by bus every day.", "goes", "go", "going", "gone"),
                MC("Choose the correct sentence.", "He usually wakes up at six.", "He usually wake up at six.", "He usually waking up at six.", "He usually is wake up at six."),
                Li("I usually have breakfast at seven and leave for work at eight.", "Listen. When does the speaker leave for work?", "At 8:00", "At 7:00", "At 9:00", "At 6:30"),
                Li("On weekends, we never get up early.", "Listen. What do they do on weekends?", "They never get up early.", "They always get up early.", "They often get up early.", "They get up at six."),
                Wr("Write the correct form: She ____ (study) English every evening.", "studies"),
                Sp("Say in English: 'I usually go to bed at eleven o'clock.'", "I usually go to bed at eleven o'clock|I usually go to bed at 11 o'clock|I usually go to bed at 11")),
            Les("Past Tense & Travel",
                "Regular past: visit - visited. Irregular past: go - went, buy - bought, eat - ate, see - saw.\nTravel words: ticket, flight, hotel, luggage, delay.",
                MC("Yesterday I ____ to the market.", "went", "go", "going", "goes"),
                MC("What is the past tense of 'buy'?", "bought", "buyed", "boughted", "buys"),
                Li("Last summer we visited Penang and stayed in a small hotel.", "Listen. Where did they stay?", "In a small hotel", "In a big hotel", "With friends", "In a tent"),
                Li("The train was late, so I missed my flight.", "Listen. Why did the speaker miss the flight?", "The train was late.", "The taxi broke down.", "The airport was closed.", "The speaker woke up late."),
                Wr("Write the past tense of 'eat'.", "ate"),
                Sp("Say in English: 'We visited my grandparents last weekend.'", "We visited my grandparents last weekend")));

        yield return Crs("en", Advanced, "English Advanced", "Debate, nuance, idioms and formal writing.",
            Les("Opinions & Debate",
                "Contrast: on the other hand, however, although, whereas.\nThe subjunctive: I suggest that he be present. / It is vital that she arrive on time.\nThird conditional: Had I known, I would have acted differently.",
                MC("Which phrase best introduces a counter-argument?", "On the other hand,", "As a result,", "For instance,", "In addition,"),
                MC("Which sentence uses the subjunctive correctly?", "I suggest that he be present.", "I suggest that he was present.", "I suggest he to be present.", "I suggest that he being present."),
                Li("Although the proposal sounds attractive, it overlooks several practical difficulties.", "Listen. What is the speaker's attitude?", "Critical of the proposal", "Fully supportive", "Indifferent", "Confused"),
                Li("Had I known about the delay, I would have taken another route.", "Listen. What does the speaker mean?", "He did not know about the delay.", "He knew about the delay.", "He took another route.", "There was no delay."),
                Wr("Complete the idiom: It's raining cats and ____.", "dogs"),
                Sp("Say in English: 'On the one hand it is cheaper, but on the other hand it takes longer.'", "On the one hand it is cheaper, but on the other hand it takes longer")),
            Les("Idioms & Formal Writing",
                "Idioms: break the ice, a piece of cake, think outside the box, better late than never.\nFormal style: I am writing to enquire about ... / I would be grateful if you could ...",
                MC("What does 'to break the ice' mean?", "To start a conversation in an awkward situation", "To damage something", "To feel very cold", "To end a friendship"),
                MC("Which sentence is the most formal?", "I am writing to enquire about the vacancy.", "Just wondering if there's a job.", "Hey, got any jobs?", "Tell me about the job."),
                Li("Don't worry, it's a piece of cake.", "Listen. What does the speaker mean?", "It is very easy.", "It is a dessert.", "It is dangerous.", "It is expensive."),
                Li("We need to think outside the box to solve this problem.", "Listen. What do they need to do?", "Think creatively", "Open a box", "Go outside", "Work faster"),
                Wr("Complete the proverb: Better late than ____.", "never"),
                Sp("Say in English: 'I would be grateful if you could reply at your earliest convenience.'", "I would be grateful if you could reply at your earliest convenience")));
    }
}
