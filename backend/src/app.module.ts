import { Module } from '@nestjs/common';
import { ConfigModule } from '@nestjs/config';
import { TypeOrmModule } from '@nestjs/typeorm';
import { ThrottlerModule } from '@nestjs/throttler';
import { typeOrmConfig } from './config/typeorm.config';
import { redisConfig } from './config/redis.config';

// Modules
import { HealthModule } from './modules/health/health.module';
import { AuthModule } from './modules/auth/auth.module';
import { PlayerModule } from './modules/player/player.module';
import { GameModule } from './modules/game/game.module';
import { EconomyModule } from './modules/economy/economy.module';
import { AnticheatModule } from './modules/anticheat/anticheat.module';
import { EventsModule } from './modules/events/events.module';
import { RemoteConfigModule } from './modules/remote-config/remote-config.module';
import { SocialModule } from './modules/social/social.module';
import { NotificationModule } from './modules/notification/notification.module';
import { IapModule } from './modules/iap/iap.module';
import { CinetPayModule } from './modules/cinetpay/cinetpay.module';
import { PaystackModule } from './modules/paystack/paystack.module';
import { VipModule } from './modules/vip/vip.module';

@Module({
  imports: [
    // Configuration
    ConfigModule.forRoot({
      isGlobal: true,
      envFilePath: '.env',
    }),

    // Database
    TypeOrmModule.forRootAsync({
      useFactory: () => typeOrmConfig(),
    }),

    // Rate limiting
    ThrottlerModule.forRoot([
      {
        ttl: parseInt(process.env.THROTTLE_TTL || '60', 10) * 1000,
        limit: parseInt(process.env.THROTTLE_LIMIT || '100', 10),
      },
    ]),

    // Feature modules
    HealthModule,
    AuthModule,
    PlayerModule,
    GameModule,
    EconomyModule,
    AnticheatModule,
    EventsModule,
    RemoteConfigModule,
    SocialModule,
    NotificationModule,
    IapModule,
    CinetPayModule,
    PaystackModule,
    VipModule,
  ],
})
export class AppModule {}
