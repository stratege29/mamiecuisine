import { Module } from '@nestjs/common';
import { TypeOrmModule } from '@nestjs/typeorm';
import { ScheduleModule } from '@nestjs/schedule';
import { EventConfig, EventProgress, Player, Transaction } from '@database/entities';
import { EventsController } from './events.controller';
import { EventsService } from './events.service';
import { EventSchedulerService } from './event-scheduler.service';

@Module({
  imports: [
    TypeOrmModule.forFeature([EventConfig, EventProgress, Player, Transaction]),
    ScheduleModule.forRoot(),
  ],
  controllers: [EventsController],
  providers: [EventsService, EventSchedulerService],
  exports: [EventsService],
})
export class EventsModule {}
