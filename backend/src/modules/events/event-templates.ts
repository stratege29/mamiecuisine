import { CreateEventDto, EventRewardDto } from './dto/create-event.dto';

interface EventTemplate {
  title_template: string;
  description_template: string;
  duration_days: number;
  default_rewards: EventRewardDto[];
}

export const EVENT_TEMPLATES: Record<string, EventTemplate> = {
  plat_de_la_semaine: {
    title_template: 'Plat de la Semaine: {{dish_name}}',
    description_template:
      'Completez {{target}} niveaux cette semaine pour gagner des recompenses!',
    duration_days: 7,
    default_rewards: [
      { day: 1, cauris: 100 },
      { day: 3, cauris: 200 },
      { day: 5, cauris: 300, item: 'OeilDeMamie' },
      { day: 7, cauris: 500, item: 'Melangeur' },
    ],
  },

  noel: {
    title_template: 'Noel en Cuisine: {{dish_name}}',
    description_template:
      'Fetez Noel avec Mamie! Completez {{target}} niveaux pour debloquer des cadeaux speciaux!',
    duration_days: 14,
    default_rewards: [
      { day: 2, cauris: 150 },
      { day: 5, cauris: 300, item: 'OeilDeMamie' },
      { day: 8, cauris: 500, item: 'Melangeur' },
      { day: 12, cauris: 800, item: 'Adjovan' },
      { day: 14, cauris: 1000, item: 'Kankankan' },
    ],
  },

  tabaski: {
    title_template: 'Tabaski Festive: {{dish_name}}',
    description_template:
      'Celebrez la Tabaski! Completez {{target}} niveaux pour des recompenses exceptionnelles!',
    duration_days: 10,
    default_rewards: [
      { day: 2, cauris: 200 },
      { day: 4, cauris: 350 },
      { day: 7, cauris: 500, item: 'OeilDeMamie' },
      { day: 10, cauris: 750, item: 'SelDuVillage' },
    ],
  },

  fete_des_meres: {
    title_template: 'Fete des Meres: Cuisinez pour Mamie!',
    description_template:
      'Honorez les mamies! Completez {{target}} niveaux et montrez votre amour en cuisine!',
    duration_days: 7,
    default_rewards: [
      { day: 1, cauris: 150 },
      { day: 3, cauris: 300, item: 'OeilDeMamie' },
      { day: 5, cauris: 500, item: 'Melangeur' },
      { day: 7, cauris: 700, item: 'Adjovan' },
    ],
  },

  independence: {
    title_template: "Fete de l'Independence: Fierté Ivoirienne!",
    description_template:
      "Celebrez le 7 Aout! Completez {{target}} niveaux aux couleurs de la Cote d'Ivoire!",
    duration_days: 7,
    default_rewards: [
      { day: 1, cauris: 200 },
      { day: 3, cauris: 400 },
      { day: 5, cauris: 600, item: 'Melangeur' },
      { day: 7, cauris: 1000, item: 'Kankankan' },
    ],
  },
};

/**
 * Creates a full CreateEventDto from a template key with optional overrides.
 * Replaces template variables like {{dish_name}} and {{target}} in title/description.
 *
 * @param templateKey - Key in EVENT_TEMPLATES (e.g. 'plat_de_la_semaine')
 * @param overrides - Partial overrides for the generated DTO fields
 * @returns A fully populated CreateEventDto ready to save
 */
export function createEventFromTemplate(
  templateKey: string,
  overrides: Partial<CreateEventDto> & { dish_name?: string; target?: number } = {},
): CreateEventDto {
  const template = EVENT_TEMPLATES[templateKey];
  if (!template) {
    throw new Error(`Unknown event template: ${templateKey}`);
  }

  const dishName = overrides.dish_name || 'Garba';
  const target =
    overrides.target || template.default_rewards[template.default_rewards.length - 1].day;

  // Replace template variables
  const title = (overrides.title || template.title_template)
    .replace('{{dish_name}}', dishName)
    .replace('{{target}}', String(target));

  const description = (overrides.description || template.description_template)
    .replace('{{dish_name}}', dishName)
    .replace('{{target}}', String(target));

  // Calculate dates
  const startDate = overrides.start_date || new Date().toISOString();
  const endDate =
    overrides.end_date ||
    new Date(Date.now() + template.duration_days * 24 * 60 * 60 * 1000).toISOString();

  // Generate event key with timestamp to ensure uniqueness
  const timestamp = Date.now();
  const eventKey =
    overrides.event_key || `${templateKey}_${dishName.toLowerCase().replace(/\s+/g, '_')}_${timestamp}`;

  return {
    event_key: eventKey,
    title,
    description,
    start_date: startDate,
    end_date: endDate,
    rewards: overrides.rewards || template.default_rewards,
    is_active: overrides.is_active !== undefined ? overrides.is_active : true,
  };
}
