import { DataSource } from 'typeorm';
import { RemoteConfig } from '../entities';

const configs: Partial<RemoteConfig>[] = [
  {
    config_key: 'game_balance',
    config_value: {
      cauris_per_star: [20, 35, 50],
      credit_mamie_amount: 200,
      credit_mamie_threshold: 100,
      ad_reward_amount: 50,
      daily_rewards: [25, 35, 50, 50, 75, 75, 100],
      power_up_costs: {
        pousse_pousse: 30,
        allume_feu: 30,
        melangeur: 40,
        oeil_de_mamie: 25,
        panier_davance: 50,
      },
      legendary_costs: {
        adjovan: 100,
        kankankan: 80,
        sel_du_village: 75,
      },
    },
  },
  {
    config_key: 'feature_flags',
    config_value: {
      events_enabled: true,
      mamie_challenge_enabled: true,
      ads_enabled: false,
      social_enabled: false,
    },
  },
  {
    config_key: 'economy_balance',
    config_value: {
      // Cauris rewards per level
      cauris_per_level_base: 50,
      cauris_level_complete_bonus: 100,
      cauris_mamie_bonus: 150,
      cauris_replay_3_stars: 30,
      cauris_welcome_gift: 500,

      // Safety net
      credit_mamie_amount: 200,
      credit_mamie_threshold: 100,

      // Market budgets by zone
      market_budget_zone_1: 150,
      market_budget_zone_2: 200,
      market_budget_zone_3: 250,
      market_budget_zone_4: 300,
      market_budget_zone_5: 300,

      // Fire decay multipliers by zone (base values)
      fire_decay_zone_1: { min: 0.3, max: 1.0 },
      fire_decay_zone_2: { min: 1.0, max: 1.5 },
      fire_decay_zone_3: { min: 1.2, max: 1.8 },
      fire_decay_zone_4: { min: 1.5, max: 2.0 },
      fire_decay_zone_5: { min: 2.0, max: 2.5 },

      // Target dishes by zone
      target_dishes_zone_1: { min: 2, max: 4 },
      target_dishes_zone_2: { min: 3, max: 5 },
      target_dishes_zone_3: { min: 5, max: 7 },
      target_dishes_zone_4: { min: 6, max: 8 },
      target_dishes_zone_5: { min: 7, max: 10 },

      // Star thresholds by zone
      star_thresholds_zone_1: [500, 1500, 3000],
      star_thresholds_zone_2: [800, 2000, 4000],
      star_thresholds_zone_3: [1200, 3000, 6000],
      star_thresholds_zone_4: [1500, 4000, 8000],
      star_thresholds_zone_5: [2000, 5000, 10000],

      // Power-up costs (extended Sprint 18)
      power_up_costs: {
        pousse_pousse: 30,
        allume_feu: 30,
        melangeur: 40,
        oeil_de_mamie: 25,
        panier_davance: 50,
        pilon: 60,
        main_de_mamie: 50,
        sablier: 35,
        derniere_chance: 40,
      },
    },
  },
  {
    config_key: 'event_templates',
    config_value: {
      plat_de_la_semaine: {
        title_template: 'Plat de la Semaine: {{dish_name}}',
        description_template: 'Completez {{target}} niveaux cette semaine!',
        duration_days: 7,
        default_rewards: [
          { day: 3, cauris: 100 },
          { day: 5, cauris: 200, item: 'OeilDeMamie' },
          { day: 7, cauris: 500, item: 'Melangeur' },
        ],
      },
      weekend_bonus: {
        title_template: 'Bonus Weekend: x2 Cauris',
        description_template: 'Tous les cauris gagnes sont doubles!',
        duration_days: 2,
        default_rewards: [{ day: 1, cauris: 200 }],
      },
      noel: {
        title_template: 'Noel en Cote d\'Ivoire',
        description_template: 'Fetes de fin d\'annee: recompenses speciales!',
        duration_days: 14,
        default_rewards: [
          { day: 3, cauris: 200 },
          { day: 7, cauris: 500, item: 'Melangeur' },
          { day: 14, cauris: 1000, item: 'RandomLegendary' },
        ],
      },
      tabaski: {
        title_template: 'Tabaski Festival',
        description_template: 'Celebrez la Tabaski avec des plats speciaux!',
        duration_days: 7,
        default_rewards: [
          { day: 3, cauris: 150 },
          { day: 7, cauris: 500, item: 'Adjovan' },
        ],
      },
      fete_des_meres: {
        title_template: 'Fete des Meres',
        description_template: 'Cuisinez pour Mamie! Recompenses speciales.',
        duration_days: 7,
        default_rewards: [
          { day: 3, cauris: 200 },
          { day: 7, cauris: 500, item: 'Kankankan' },
        ],
      },
      independence: {
        title_template: 'Fete de l\'Independence',
        description_template: 'Vive la Cote d\'Ivoire! 7 Aout.',
        duration_days: 7,
        default_rewards: [
          { day: 3, cauris: 300 },
          { day: 7, cauris: 1000, item: 'SelDuVillage' },
        ],
      },
    },
  },
];

export async function seedRemoteConfig(dataSource: DataSource) {
  const remoteConfigRepository = dataSource.getRepository(RemoteConfig);

  console.log('📡 Seeding remote config...');

  for (const config of configs) {
    const existing = await remoteConfigRepository.findOne({
      where: { config_key: config.config_key },
    });

    if (!existing) {
      await remoteConfigRepository.save(
        remoteConfigRepository.create(config),
      );
      console.log(`  ✅ Created config: ${config.config_key}`);
    } else {
      console.log(`  ⏭️  Config already exists: ${config.config_key}`);
    }
  }

  console.log(`📡 Remote config seeding complete (${configs.length} entries)`);
}
