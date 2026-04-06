import { Injectable, Logger } from '@nestjs/common';
import { Cron } from '@nestjs/schedule';
import { EventsService } from './events.service';

/**
 * Automatically schedules weekly "Plat de la Semaine" events.
 * Runs every Monday at 00:00 UTC, rotating through featured Ivorian dishes.
 */
@Injectable()
export class EventSchedulerService {
  private readonly logger = new Logger(EventSchedulerService.name);

  /**
   * Rotating list of featured dishes for the weekly event.
   */
  private static readonly FEATURED_DISHES: string[] = [
    'Garba',
    'Alloco',
    'AttiekePoisson',
    'Kedjenou',
    'FoutouBanane',
    'PlacaliSauceGraine',
    'Sauce Claire',
    'Soupe de Poisson',
  ];

  /**
   * Current index in the dish rotation.
   * Persists in-memory; resets on server restart (will pick up
   * based on modulo so the rotation continues predictably).
   */
  private currentDishIndex = 0;

  constructor(private readonly eventsService: EventsService) {}

  /**
   * Cron job: fires every Monday at 00:00 UTC.
   * Creates a new "Plat de la Semaine" event using the next dish in the rotation.
   */
  @Cron('0 0 * * 1', {
    name: 'plat_de_la_semaine_auto',
    timeZone: 'UTC',
  })
  async handleWeeklyPlatCreation(): Promise<void> {
    const dish =
      EventSchedulerService.FEATURED_DISHES[
        this.currentDishIndex % EventSchedulerService.FEATURED_DISHES.length
      ];

    this.logger.log(
      `Creating weekly "Plat de la Semaine" event for dish: ${dish} (index: ${this.currentDishIndex})`,
    );

    try {
      const event = await this.eventsService.createFromTemplate(
        'plat_de_la_semaine',
        { dish_name: dish },
      );

      this.logger.log(
        `Successfully created "Plat de la Semaine" event: ${event.event_key} (id: ${event.id})`,
      );

      // Advance to the next dish for the following week
      this.currentDishIndex =
        (this.currentDishIndex + 1) % EventSchedulerService.FEATURED_DISHES.length;
    } catch (error) {
      this.logger.error(
        `Failed to create weekly "Plat de la Semaine" event for dish: ${dish}`,
        error instanceof Error ? error.stack : String(error),
      );
    }
  }
}
