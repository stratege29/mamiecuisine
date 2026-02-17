import { Module } from '@nestjs/common';
import { TypeOrmModule } from '@nestjs/typeorm';
import { RemoteConfig } from '@database/entities';
import { RemoteConfigController } from './remote-config.controller';
import { RemoteConfigService } from './remote-config.service';
import { AnticheatModule } from '../anticheat/anticheat.module';

@Module({
  imports: [
    TypeOrmModule.forFeature([RemoteConfig]),
    AnticheatModule, // Provides REDIS_CLIENT
  ],
  controllers: [RemoteConfigController],
  providers: [RemoteConfigService],
  exports: [RemoteConfigService],
})
export class RemoteConfigModule {}
