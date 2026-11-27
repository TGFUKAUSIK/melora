using System.Collections.Generic;

namespace Melora.Lyrics;

public static class WordPictures
{
	public static readonly (string Symbol, string[] Words)[] Groups = new(string, string[])[109]
	{
		("heart.fill", new string[7] { "love", "loved", "lover", "lovers", "loving", "heart", "hearts" }),
		("moon.fill", new string[5] { "moon", "night", "nights", "tonight", "midnight" }),
		("sun.max.fill", new string[5] { "sun", "sunshine", "summer", "sunny", "daylight" }),
		("sunrise.fill", new string[4] { "morning", "sunrise", "dawn", "mornings" }),
		("sunset.fill", new string[3] { "sunset", "evening", "dusk" }),
		("star.fill", new string[3] { "star", "stars", "starlight" }),
		("sparkles", new string[9] { "magic", "shine", "shining", "glitter", "sparkle", "diamond", "diamonds", "gold", "golden" }),
		("cloud.fill", new string[6] { "cloud", "clouds", "cloudy", "sky", "skies", "heaven" }),
		("cloud.rain.fill", new string[3] { "rain", "raining", "rainy" }),
		("cloud.bolt.fill", new string[3] { "storm", "storms", "thunder" }),
		("drop.fill", new string[7] { "tear", "tears", "cry", "crying", "cried", "water", "wet" }),
		("snowflake", new string[6] { "snow", "cold", "ice", "frozen", "winter", "freeze" }),
		("flame.fill", new string[9] { "fire", "burn", "burning", "burned", "burnt", "hot", "flame", "flames", "heat" }),
		("bolt.fill", new string[5] { "lightning", "electric", "shock", "energy", "power" }),
		("wind", new string[5] { "wind", "breeze", "blow", "blowing", "air" }),
		("rainbow", new string[3] { "rainbow", "colors", "colours" }),
		("alarm.fill", new string[4] { "wake", "awake", "alarm", "waking" }),
		("clock.fill", new string[8] { "time", "clock", "hour", "hours", "minute", "minutes", "late", "seconds" }),
		("hourglass", new string[3] { "wait", "waiting", "waited" }),
		("infinity", new string[5] { "forever", "always", "eternity", "infinite", "endless" }),
		("calendar", new string[9] { "today", "tomorrow", "yesterday", "days", "weekend", "friday", "saturday", "sunday", "monday" }),
		("bed.double.fill", new string[5] { "bed", "sleep", "sleeping", "asleep", "pillow" }),
		("moon.zzz.fill", new string[5] { "dream", "dreams", "dreaming", "dreamer", "tired" }),
		("car.fill", new string[10] { "car", "cars", "drive", "driving", "drove", "ride", "riding", "cadillac", "benz", "wheels" }),
		("road.lanes", new string[6] { "road", "roads", "highway", "street", "streets", "miles" }),
		("airplane", new string[7] { "fly", "flying", "flew", "plane", "airplane", "flight", "wings" }),
		("sailboat.fill", new string[4] { "boat", "ship", "sail", "sailing" }),
		("house.fill", new string[3] { "home", "house", "room" }),
		("door.left.hand.open", new string[5] { "door", "doors", "leave", "leaving", "left" }),
		("building.2.fill", new string[7] { "city", "town", "downtown", "york", "vegas", "paris", "london" }),
		("globe.americas.fill", new string[5] { "world", "earth", "globe", "everywhere", "planet" }),
		("map.fill", new string[4] { "map", "lost", "wander", "wandering" }),
		("phone.fill", new string[7] { "phone", "call", "calling", "called", "ring", "hotline", "telephone" }),
		("message.fill", new string[5] { "text", "texting", "texts", "message", "messages" }),
		("envelope.fill", new string[3] { "letter", "letters", "mail" }),
		("camera.fill", new string[5] { "photo", "photos", "picture", "pictures", "camera" }),
		("tv.fill", new string[3] { "tv", "television", "screen" }),
		("music.note", new string[5] { "song", "songs", "music", "melody", "tune" }),
		("music.mic", new string[5] { "sing", "singing", "sang", "voice", "chorus" }),
		("headphones", new string[3] { "headphones", "listen", "listening" }),
		("guitars.fill", new string[3] { "guitar", "guitars", "band" }),
		("pianokeys", new string[1] { "piano" }),
		("radio.fill", new string[2] { "radio", "stereo" }),
		("speaker.wave.3.fill", new string[7] { "loud", "louder", "speaker", "speakers", "sound", "bass", "volume" }),
		("eye.fill", new string[9] { "eye", "eyes", "see", "seeing", "saw", "look", "looking", "watch", "watching" }),
		("eye.slash.fill", new string[4] { "blind", "hide", "hiding", "hidden" }),
		("ear.fill", new string[3] { "hear", "hearing", "heard" }),
		("mouth.fill", new string[6] { "lips", "kiss", "kissing", "kisses", "mouth", "tongue" }),
		("hand.raised.fill", new string[3] { "hand", "hands", "stop" }),
		("hands.clap.fill", new string[3] { "clap", "clapping", "applause" }),
		("hand.wave.fill", new string[5] { "hello", "goodbye", "bye", "wave", "waving" }),
		("figure.walk", new string[4] { "walk", "walking", "walked", "steps" }),
		("figure.run", new string[5] { "run", "running", "ran", "chase", "chasing" }),
		("figure.dance", new string[5] { "dance", "dancing", "danced", "dancer", "floor" }),
		("figure.fall", new string[4] { "fall", "falling", "fell", "fallen" }),
		("figure.2.arms.open", new string[5] { "hold", "holding", "hug", "arms", "embrace" }),
		("brain.head.profile", new string[8] { "mind", "think", "thinking", "thought", "thoughts", "memory", "memories", "remember" }),
		("person.2.fill", new string[4] { "together", "friend", "friends", "couple" }),
		("person.3.fill", new string[4] { "crowd", "people", "everybody", "everyone" }),
		("crown.fill", new string[5] { "king", "queen", "crown", "royal", "throne" }),
		("dollarsign.circle.fill", new string[10] { "money", "cash", "rich", "dollar", "dollars", "pay", "paid", "million", "millions", "bank" }),
		("gift.fill", new string[3] { "gift", "gifts", "present" }),
		("key.fill", new string[2] { "key", "keys" }),
		("lock.fill", new string[3] { "lock", "locked", "cage" }),
		("lock.open.fill", new string[4] { "open", "unlock", "free", "freedom" }),
		("bird.fill", new string[2] { "bird", "birds" }),
		("pawprint.fill", new string[4] { "dog", "dogs", "cat", "cats" }),
		("fish.fill", new string[1] { "fish" }),
		("leaf.fill", new string[5] { "leaf", "leaves", "green", "garden", "spring" }),
		("tree.fill", new string[4] { "tree", "trees", "forest", "woods" }),
		("camera.macro", new string[5] { "flower", "flowers", "rose", "roses", "bloom" }),
		("wineglass.fill", new string[7] { "wine", "drink", "drinking", "drunk", "bottle", "champagne", "whiskey" }),
		("cup.and.saucer.fill", new string[2] { "coffee", "tea" }),
		("birthday.cake.fill", new string[3] { "birthday", "cake", "candles" }),
		("fork.knife", new string[5] { "eat", "eating", "food", "dinner", "hungry" }),
		("smoke.fill", new string[4] { "smoke", "smoking", "ashes", "ash" }),
		("pills.fill", new string[5] { "pill", "pills", "medicine", "drug", "drugs" }),
		("cross.case.fill", new string[2] { "doctor", "hospital" }),
		("bandage.fill", new string[9] { "hurt", "hurts", "hurting", "pain", "wound", "scar", "scars", "bleed", "bleeding" }),
		("questionmark.circle.fill", new string[4] { "why", "question", "questions", "wonder" }),
		("face.smiling.inverse", new string[5] { "smile", "smiling", "happy", "laugh", "laughing" }),
		("gamecontroller.fill", new string[2] { "game", "games" }),
		("book.fill", new string[5] { "book", "books", "story", "stories", "chapter" }),
		("pencil", new string[4] { "write", "wrote", "writing", "written" }),
		("film.fill", new string[4] { "movie", "movies", "film", "scene" }),
		("paperplane.fill", new string[3] { "send", "sent", "sending" }),
		("arrow.up", new string[5] { "up", "rise", "rising", "higher", "climb" }),
		("arrow.down", new string[5] { "down", "low", "lower", "sink", "sinking" }),
		("arrow.uturn.backward", new string[4] { "back", "return", "again", "returning" }),
		("mountain.2.fill", new string[4] { "mountain", "mountains", "hill", "hills" }),
		("beach.umbrella.fill", new string[4] { "beach", "sand", "island", "vacation" }),
		("water.waves", new string[7] { "ocean", "sea", "waves", "river", "tide", "swim", "swimming" }),
		("umbrella.fill", new string[1] { "umbrella" }),
		("shield.fill", new string[3] { "safe", "protect", "shield" }),
		("dice.fill", new string[6] { "chance", "chances", "luck", "lucky", "gamble", "roll" }),
		("theatermasks.fill", new string[7] { "pretend", "fake", "mask", "masks", "lies", "lie", "lying" }),
		("eyeglasses", new string[2] { "glasses", "shades" }),
		("tshirt.fill", new string[3] { "shirt", "clothes", "dress" }),
		("flag.fill", new string[2] { "flag", "flags" }),
		("trophy.fill", new string[5] { "win", "winning", "won", "champion", "winner" }),
		("lightbulb.fill", new string[4] { "light", "lights", "bright", "idea" }),
		("bell.fill", new string[2] { "bell", "bells" }),
		("party.popper.fill", new string[3] { "party", "celebrate", "parties" }),
		("balloon.fill", new string[2] { "balloon", "balloons" }),
		("scissors", new string[2] { "cut", "cutting" }),
		("link", new string[3] { "chain", "chains", "tied" }),
		("hammer.fill", new string[4] { "break", "breaking", "broke", "broken" }),
		("exclamationmark.triangle.fill", new string[4] { "danger", "dangerous", "warning", "careful" }),
		("wand.and.stars", new string[4] { "spell", "wish", "wishes", "miracle" })
	};

	private static readonly Dictionary<string, string> Table = Build();

	public static string? Symbol(string word)
	{
		if (!Table.TryGetValue(WordTiming.Letters(word.ToLowerInvariant()), out string value))
		{
			return null;
		}
		return value;
	}

	private static Dictionary<string, string> Build()
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>();
		(string, string[])[] groups = Groups;
		for (int i = 0; i < groups.Length; i++)
		{
			(string, string[]) tuple = groups[i];
			string item = tuple.Item1;
			string[] item2 = tuple.Item2;
			foreach (string key in item2)
			{
				dictionary[key] = item;
			}
		}
		return dictionary;
	}
}
