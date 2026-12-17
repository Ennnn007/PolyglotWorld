using PolyglotWorld.Models;
using static PolyglotWorld.Data.Qb;
using static PolyglotWorld.Models.CourseLevel;

namespace PolyglotWorld.Data;

public static partial class ContentData
{
    private static IEnumerable<CourseDef> Spanish()
    {
        yield return Crs("es", Beginner, "Spanish for Beginners", "Greetings, numbers and family in Spanish.",
            Les("Saludos (Greetings)",
                "Hola = hello, Buenos días = good morning, Buenas noches = good night\nGracias = thank you, Adiós = goodbye, Hasta luego = see you later\nMe llamo ... = My name is ...\nMucho gusto = Nice to meet you",
                MC("What does 'Buenos días' mean?", "Good morning", "Good night", "Goodbye", "Thank you"),
                MC("How do you say 'thank you' in Spanish?", "Gracias", "Adiós", "Perdón", "Hola"),
                Li("Hola, me llamo Carlos.", "Listen. What is the speaker's name?", "Carlos", "Carmen", "Pablo", "Luis"),
                Li("Mucho gusto, hasta luego.", "Listen. What does the speaker say?", "Nice to meet you, see you later.", "Good morning, thank you.", "Sorry, goodbye forever.", "Hello, how are you?"),
                Wr("Write 'Good night' in Spanish.", "Buenas noches"),
                Sp("Say 'Hello, how are you?' in Spanish.", "Hola, ¿cómo estás?|Hola, ¿cómo está?|Hola, ¿qué tal?")),
            Les("Numbers & Family",
                "uno 1, dos 2, tres 3, cuatro 4, cinco 5 ... diez 10\nmadre = mother, padre = father, hermano = brother, hermana = sister\nTengo ... = I have ...",
                MC("What does 'tres' mean?", "3", "2", "4", "10"),
                MC("What does 'hermana' mean?", "Sister", "Brother", "Mother", "Aunt"),
                Li("Tengo dos hermanos.", "Listen. How many siblings does the speaker have?", "Two", "One", "Three", "None"),
                Li("Mi madre se llama Ana.", "Listen. What is the mother's name?", "Ana", "Rosa", "Marta", "Elena"),
                Wr("Write the number 5 in Spanish.", "cinco"),
                Sp("Say 'I have a sister.' in Spanish.", "Tengo una hermana")));

        yield return Crs("es", Intermediate, "Spanish Intermediate", "Restaurants, travel and the past tense in Spanish.",
            Les("En el restaurante (At the restaurant)",
                "Quisiera ... = I would like ...\nLa cuenta, por favor = The bill, please\nUna mesa para dos = a table for two\nel menú / la carta = the menu",
                MC("What does 'La cuenta, por favor' mean?", "The bill, please.", "The menu, please.", "A table for two.", "Water, please."),
                MC("Which word means 'I would like'?", "Quisiera", "Tengo", "Estoy", "Vamos"),
                Li("Quisiera una mesa para dos personas.", "Listen. What does the speaker want?", "A table for two", "A table for four", "The bill", "Take-away food"),
                Li("Voy a pedir una sopa y un jugo de naranja.", "Listen. What will the speaker order?", "Soup and orange juice", "Salad and water", "Soup and coffee", "Pizza and juice"),
                Wr("Write 'the menu' in Spanish.", "el menú|la carta|el menu"),
                Sp("Say 'The bill, please.' in Spanish.", "La cuenta, por favor")),
            Les("De viaje (Travel & the past tense)",
                "Pretérito (past): ir → fui, comer → comí, viajar → viajé, comprar → compré\nayer = yesterday, el año pasado = last year\nun billete de tren = a train ticket",
                MC("Complete: Ayer ____ al cine. (ir)", "fui", "voy", "iré", "iba"),
                MC("Which form means 'I traveled'?", "Viajé", "Viajo", "Viajaré", "Viajaba"),
                Li("El año pasado visité Madrid con mi familia.", "Listen. Where did the speaker go last year?", "Madrid", "Barcelona", "Sevilla", "Valencia"),
                Li("Compré un billete de tren para mañana.", "Listen. What did the speaker buy?", "A train ticket for tomorrow", "A plane ticket", "A bus ticket for today", "A hotel room"),
                Wr("Write the preterite of 'comer' for 'yo' (I ate).", "comí"),
                Sp("Say 'Yesterday I went to the beach.' in Spanish.", "Ayer fui a la playa")));

        yield return Crs("es", Advanced, "Spanish Advanced", "The subjunctive, formal Spanish and sayings.",
            Les("El subjuntivo (The subjunctive)",
                "Espero que + subjunctive: Espero que vengas.\nDudo que / Es importante que / Quiero que + subjunctive\nSi + imperfect subjunctive, conditional: Si tuviera dinero, viajaría.",
                MC("Complete: Espero que tú ____ pronto. (venir)", "vengas", "vienes", "vendrás", "venías"),
                MC("Which sentence uses the subjunctive correctly?", "Dudo que ella tenga tiempo.", "Dudo que ella tiene tiempo.", "Dudo que ella tendrá tiempo.", "Dudo que ella tuvo tiempo."),
                Li("Es importante que todos lleguen a tiempo.", "Listen. What is important?", "That everyone arrives on time", "That everyone leaves early", "That nobody comes", "That the bus is late"),
                Li("Si tuviera más dinero, viajaría por todo el mundo.", "Listen. What does the speaker mean?", "He would travel the world if he had more money.", "He has a lot of money.", "He hates travelling.", "He travelled last year."),
                Wr("Complete: Quiero que tú me ____. (ayudar, subjunctive)", "ayudes"),
                Sp("Read aloud: Ojalá pueda visitar España el próximo año.", "Ojalá pueda visitar España el próximo año")),
            Les("Formal Spanish & Sayings",
                "Estar en las nubes = to be daydreaming\nMás vale tarde que nunca = better late than never\nLe agradecería que ... = I would be grateful if ...\nEstimado señor ..., le escribo para ... = Dear Sir, I am writing to ...",
                MC("What does 'estar en las nubes' mean?", "To be distracted / daydreaming", "To be on a plane", "To be very happy", "To be sad"),
                MC("Which sentence is the most formal?", "Le agradecería que me respondiera lo antes posible.", "Respóndeme ya.", "Contéstame cuando puedas.", "Dime algo pronto."),
                Li("Más vale tarde que nunca.", "Listen. What does the saying mean?", "It is better to do something late than never.", "Being late is always bad.", "Never be late.", "Do it as fast as possible."),
                Li("Estimado señor García, le escribo para solicitar información.", "Listen. What is the purpose of the message?", "To request information", "To complain", "To say thank you", "To resign"),
                Wr("Complete the saying: Más vale tarde que ____.", "nunca"),
                Sp("Read aloud: Le agradezco mucho su atención.", "Le agradezco mucho su atención")));
    }
}
